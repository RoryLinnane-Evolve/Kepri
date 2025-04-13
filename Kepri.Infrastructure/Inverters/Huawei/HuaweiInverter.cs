using System;
using Kepri.Domain.Entities;
using Microsoft.Extensions.Logging;
using System.Configuration;

using Microsoft.Extensions.Configuration;


using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Newtonsoft.Json;
using Kepri.Infrastructure.Inverters.GenericModels;
using Kepri.Domain.Inverters;
using Kepri.Domain.Inverters.Huawei;
using Kepri.Infrastructure.Extensions;
using NuGet.Protocol;

namespace Kepri.Infrastructure.Inverters.Huawei;

public class HuaweiInverter : BaseInverter, IInverter
{
    public HuaweiInverter(
        PVPlant basePlant, 
        IRedisCacheService cache, 
        ILogger logger,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory) 
        : base(
            basePlant,
            cache,
            logger,
            configuration,
            httpClientFactory
        )
        {
        
    }

    public override double GetCurrentSoc()
    {
        string key = $"XSRF_{BasePlant.Id}";

        string XSRFTOKEN = _cache.GetData<string>(key)!;
        if (XSRFTOKEN is null)
        {
            XSRFTOKEN = GetInverterToken();
            _cache.SetData(key, XSRFTOKEN);
        }
        StringContent content = new StringContent($"{{\"plantCodes\":\"{BasePlant.PlantCodes}\"}}", Encoding.UTF8, "application/json");
        content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
        var result = _httpClient.PostAsync($"https://{BasePlant.IpAddress}:27200/rest/openapi/pvms/v1/vpp/plantRealtimeKpi", content).Result;
        if (!result.IsSuccessStatusCode)
            return -1;
        RealtimeAnalyticsV7Response? analytics = JsonConvert.DeserializeObject<RealtimeAnalyticsV7Response>(result.Content.ReadAsStringAsync().Result);

        if (analytics is not null)
            return analytics.data[0].dataItemMap.batterySOC * (double)BasePlant.BatteryCapacity! / 100;
        else
            return -1;
    }

    public async override Task<RealTimeData> GetRealTimeData()
    {
        _logger.LogInformation($"Analytics collected for {BasePlant.Id}: {BasePlant.Name}...");
        RealTimeData dataToInsert;
        //gets the inverter api token
        string key = $"XSRF_{BasePlant.Id}";
        string XSRFTOKEN = _cache.GetData<string>(key)!;
        if (XSRFTOKEN is null)
        {
            XSRFTOKEN = GetInverterToken();
            _cache.SetData(key, XSRFTOKEN);
        }
        //Sets the body of the request
        StringContent content = new StringContent($"{{\"plantCodes\":\"{BasePlant.PlantCodes}\"}}", Encoding.UTF8, "application/json");
        content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
        HttpResponseMessage result;
        try
        {
            result = await _httpClient.PostAsync($"https://{BasePlant.IpAddress}:27200/rest/openapi/pvms/v1/vpp/plantRealtimeKpi", content);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "probably timed out");
            return new RealTimeData();
        }
        if (result.IsSuccessStatusCode)
        {
            //gets the analytics from the result as a string
            RealtimeAnalyticsV7Response? analytics = JsonConvert.DeserializeObject<RealtimeAnalyticsV7Response>(result.Content.ReadAsStringAsync().Result);
            if (analytics is not null)
            {
                dataToInsert = new()
                {
                    PlantId = BasePlant.Id,
                    TimeStamp = DateTime.Now,
                    BatteryDOD = analytics.data[0].dataItemMap.batteryDOD,
                    BatterySOC = analytics.data[0].dataItemMap.batterySOC,
                    LoadPower = analytics.data[0].dataItemMap.loadPower,
                    MeterPower = analytics.data[0].dataItemMap.meterPower,
                    BatteryPower = analytics.data[0].dataItemMap.batteryPower,
                    PVPower = analytics.data[0].dataItemMap.pvPower,
                };
            }
            else
            {
                _logger.LogError("Error deserializing the realtime analytics from V7 inverter api.");
                return new RealTimeData();
            }
        }
        else
        {
            _logger.LogError("Error getting data from V7 inverter api");
            return new RealTimeData();
        }

        //Changes the content for the V6 api
        content = new StringContent($"{{\"stationCodes\":\"{BasePlant.PlantCodes}\"}}", Encoding.UTF8, "application/json");
        content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);

        result = await _httpClient.PostAsync($"https://{BasePlant.IpAddress}:27200/thirdData/getStationRealKpi", content);
        if (result.IsSuccessStatusCode)
        {
            string json = await result.Content.ReadAsStringAsync();
            var data = JsonConvert.DeserializeObject<RealtimeAnalyticsV6Response>(json)!;
            if (data is not null)
                dataToInsert.DayIncome = data.data[0].dataItemMap.day_income;
            else
            {
                _logger.LogError("Error deserializing the realtime analytics from V6 inverter api");
            }
        }
        else
        {
            _logger.LogError("Error getting data from V6 inverter api");
        }

        
        return dataToInsert;
    }

    public override async void SetNightChargeDischargeJobs()
    {
        try{
            var nightlyTasks = GetNightlyTasks();
            WorkingModeRequest workingMode = new(BasePlant, InverterOperationMode.TOU,RedundantPVEPriority.FEEDTOGRID, nightlyTasks.ToHuawei());
            string key = $"XSRF_{BasePlant.Id}";

            string XSRFTOKEN = _cache.GetData<string>(key)!;
            if (XSRFTOKEN is null)
            {
                XSRFTOKEN = GetInverterToken();
                _cache.SetData(key, XSRFTOKEN);
            }
            StringContent content = new StringContent(workingMode.ToJson(), Encoding.UTF8, "application/json");
            content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
            var response = await _httpClient.PostAsync($"https://{BasePlant.IpAddress}:27200/rest/openapi/pvms/nbi/v1/control/battery/mode/async-task", content);
            if(!response.IsSuccessStatusCode){
                _logger.LogError($"Error when setting the` working mode of the inverter of plant {BasePlant.Id} : {BasePlant.Name}.\nHttpRequest returned a failure code: {response.Content.ReadAsStringAsync().Result}.");
                return;
            }
            _logger.LogInformation($"Set working mode of plant {BasePlant.Id} : {BasePlant.Name}. response: {response.Content.ReadAsStringAsync().Result}");
            
        } catch (Exception ex){
            _logger.LogError(ex, $"Error when setting the working mode of the inverter of plant {BasePlant.Id} : {BasePlant.Name}., ");
        }
    }

    public override void SetSettings()
    {
        throw new NotImplementedException();
    }

    public override string GetInverterToken()
    {
        var url = "https://eu5.fusionsolar.huawei.com/thirdData/login";
        var content = new StringContent($"{{\"userName\":\"{_configuration["CianLogin:userName"]!}\",\"systemCode\":\"{_configuration["CianLogin:systemCode"]!}\"}}", Encoding.UTF8, "application/json");

        var response = _httpClient.PostAsync(url, content).Result;

        if (response.IsSuccessStatusCode)
        {
            IEnumerable<string> tokens;
            response.Headers.TryGetValues("xsrf-token", out tokens!);
            if(tokens is null)
            {
                _logger.LogError("Could not retrieve Inverter token for huawei inverter of plant Id: {plantId}", BasePlant.Id);
                return "NO-TOKEN";
            }
            string token = tokens.First();
            return token;
        }
        else
        {
            Console.WriteLine("Request failed with status code: " + response.StatusCode);
            return response.StatusCode.ToString();
        }
    }
}
