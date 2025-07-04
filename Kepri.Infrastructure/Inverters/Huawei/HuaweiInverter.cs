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
using Kepri.Infrastructure.DB;
using Kepri.Domain.DBModels;
using Quartz;
using Kepri.Infrastructure.BackgroundJobs.Battery;
using NuGet.Packaging;
using Microsoft.AspNetCore.DataProtection.KeyManagement.Internal;
using System.Linq.Expressions;

namespace Kepri.Infrastructure.Inverters.Huawei;

public class HuaweiInverter : BaseInverter, IInverter
{
    public  HuaweiDetail _details { get; private set; }
    private IScheduler _scheduler;
    public HuaweiInverter(
        PvPlant basePlant, 
        IRedisCacheService cache, 
        ILogger logger,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        IScheduler scheduler,
        HuaweiDetail details) 
        : base(
            basePlant,
            cache,
            logger,
            configuration,
            httpClientFactory
        )
        {
        _details = details;
        _scheduler=scheduler;
    }

    public override async Task<double> GetCurrentSoc()
    {
        string XSRFTOKEN=GetInverterToken();
        StringContent content = new StringContent($"{{\"plantCodes\":\"{_details.PlantCodes}\"}}", Encoding.UTF8, "application/json");
        content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);

        var result = await _httpClient.PostAsync(
            $"https://{_details.IpAddress.DecryptSecret()}:27200/rest/openapi/pvms/v1/vpp/plantRealtimeKpi", 
            content
        );
        
        if (!result.IsSuccessStatusCode)
            return -1;
        RealtimeAnalyticsV7Response? analytics = JsonConvert.DeserializeObject<RealtimeAnalyticsV7Response>(result.Content.ReadAsStringAsync().Result);

        if (analytics is not null)
            return analytics.data[0].dataItemMap.batterySOC * (double)BasePlant.BatteryCapacity! / 100;
        else
            return -1;
    }

    public async override Task<RealtimeDatum> GetRealTimeData()
    {
        _logger.LogInformation($"Analytics collecttion starting for {BasePlant.Id}: {BasePlant.Name}...");
        RealtimeDatum dataToInsert;
        //gets the inverter api token
        string XSRFTOKEN = GetInverterToken();
        //Sets the body of the request
        StringContent content = new StringContent($"{{\"plantCodes\":\"{_details.PlantCodes}\"}}", Encoding.UTF8, "application/json");
        content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
        HttpResponseMessage result;
        try
        {
            result = await _httpClient.PostAsync(
                $"https://{_details.IpAddress.DecryptSecret()}:27200/rest/openapi/pvms/v1/vpp/plantRealtimeKpi", 
                content
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "probably timed out");
            return new RealtimeDatum();
        }


        //Checks if the request was successful
        if (result.IsSuccessStatusCode)
        {
            //gets the analytics from the result as a string
            RealtimeAnalyticsV7Response? analytics = JsonConvert.DeserializeObject<RealtimeAnalyticsV7Response>(result.Content.ReadAsStringAsync().Result);
            if (analytics is not null){
                dataToInsert = new(){
                    PlantId = BasePlant.Id,
                    Timestamp = DateTime.Now,
                    BatteryDod = analytics.data[0].dataItemMap.batteryDOD,
                    BatterySoc = analytics.data[0].dataItemMap.batterySOC,
                    LoadPower = analytics.data[0].dataItemMap.loadPower,
                    MeterPower = analytics.data[0].dataItemMap.meterPower,
                    BatteryPower = analytics.data[0].dataItemMap.batteryPower,
                    PvPower = analytics.data[0].dataItemMap.pvPower,
                };
            }
            else
            {
                _logger.LogError("Error deserializing the realtime analytics from V7 inverter api.");
                return new RealtimeDatum();
            }
        }
        else
        {
            _logger.LogError("Error getting data from V7 inverter api");
            return new RealtimeDatum();
        }

        //Changes the content for the V6 api
        content = new StringContent(
            $"{{\"stationCodes\":\"{_details.PlantCodes}\"}}", 
            Encoding.UTF8, 
            "application/json"
        );

        content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);

        result = await _httpClient.PostAsync(
            $"https://{_details.IpAddress.DecryptSecret()}:27200/thirdData/getStationRealKpi", 
            content
        );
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
            var nightlyTasks = (await GetNightlyTasks()).ToHuaweiDispatch(BasePlant,_details);
            WorkingModeRequest workingMode = new(BasePlant, _details, InverterOperationMode.THIRDPARTYDISPATCH);

            string key = $"XSRF_{BasePlant.Id}";

            string XSRFTOKEN = GetInverterToken();
            StringContent content = new StringContent(workingMode.ToJson(), Encoding.UTF8, "application/json");
            content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
            
            var response = await _httpClient.PostAsync(
                $"https://{_details.IpAddress.DecryptSecret()}:27200/rest/openapi/pvms/nbi/v1/control/battery/mode/async-task", 
                content
            );
            
            if(!response.IsSuccessStatusCode){
                _logger.LogError(
                    @"Error when setting the` working mode of the inverter of plant {BasePlant.Id} : {BasePlant.Name}.
                    HttpRequest returned a failure code: {response.Content.ReadAsStringAsync().Result}.", 
                    BasePlant.Id, 
                    BasePlant.Name, 
                    response.Content.ReadAsStringAsync().Result);
                return;
            }
            
            _logger.LogInformation($"Set working mode of plant {BasePlant.Id} : {BasePlant.Name}. response: {response.Content.ReadAsStringAsync().Result}");

            foreach (var task  in nightlyTasks)
            {
                JobDataMap map = [
                    new (
                        "plant",
                        JsonConvert.SerializeObject(BasePlant)
                    ),
                    new(
                        "details",
                        JsonConvert.SerializeObject(_details)
                    ),
                    new(
                        "task",
                        JsonConvert.SerializeObject(task)
                    )
                ];
                var job = JobBuilder.Create<HuaweiChargeDischargeJob>()
                    .WithIdentity($"{BasePlant.Id} : {Guid.NewGuid()}", "HUAWEI_BATTERY_CONTROL_JOBS")
                    .SetJobData(map)
                    .Build();

                var trigger = TriggerBuilder.Create()
                    .WithIdentity($"{BasePlant.Id} : {Guid.NewGuid()}", "HUAWEI_BATTERY_CONTROL_TRIGGERS")
                    .StartAt(task.startTime)
                    .Build();
                await _scheduler.ScheduleJob(job,trigger);
            }
            
        } catch (Exception ex){
            _logger.LogError(
                ex, 
                $"Error when setting the working mode of the inverter of plant {BasePlant.Id} : {BasePlant.Name}., "
            );
        }
    }

    /// <summary>
    /// Sends the json string to the inverter. Has to be a Dispatch task serialized.
    /// </summary>
    /// <param name="taskJson"></param>
    /// <returns></returns>
    public async Task SendDispatchTask(string taskJson){
        try{
            _logger.LogInformation("Sending Job to the Huawei Inverter with task: {task}", taskJson);
            string XSRFTOKEN = GetInverterToken();
            var content = new StringContent(taskJson);
            content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);

            var result = await _httpClient.PostAsync(
                $"http://{_details!.IpAddress.DecryptSecret()}:27200/rest/openapi/pvms/nbi/v1/control/battery/battery-dispatch/async-task",
                content 
                );

            _logger.LogInformation("Response from Job: {response}", await result.Content.ReadAsStringAsync());
        }catch(Exception ex){
            _logger.LogError(ex, "Error when trying to send the dispatch job to the huawei inverter {id} : {name}", BasePlant.Id, BasePlant.Name);
        }
    }

    /// <summary>
    /// Sets the working mode of the inverter, controls the flow. 
    /// the flow of what -> 
    /// the currency -> 
    /// the current -> 
    /// the amps -> 
    /// the energy -> 
    /// Kepri to the moon
    /// </summary>
    /// <param name="workingMode"></param>
    public async void SetWorkingMode(WorkingModeRequest workingMode)
    {
        if(workingMode.tasks.IsNullOrEmpty())
            return;
        var content = new StringContent(JsonConvert.SerializeObject(workingMode));
        content.Headers.Add("XSRF-TOKEN",GetInverterToken());

        var response = await _httpClient.PostAsync(
            $"https://{_details.IpAddress.DecryptSecret()}:27200/rest/openapi/pvms/nbi/v1/control/battery/mode/async-task", 
            content
        );

        if(response.IsSuccessStatusCode)
            _logger.LogInformation("WorkingMode of Huawei inverter successfully set to {workingmode}", workingMode.tasks![0].operationMode);
    }

    /// <summary>
    /// Gets the inverter XSRF token from cache or the huawei portal.
    /// </summary>
    /// <returns>The inverters XSRF TOKEN, valid for an hour or so.</returns>
    public string GetInverterToken()
    {
        try{
            string token;
            string key = $"XSRF_{BasePlant.Id}";
            token = _cache.GetData<string>(key)!;
            if (token is not null)
            {
                return token;
            }

            var url = "https://eu5.fusionsolar.huawei.com/thirdData/login";
            var content = new StringContent($"{{\"userName\":\"{_details.UserName.DecryptSecret()}\",\"systemCode\":\"{_details.SystemCode.DecryptSecret()}\"}}", Encoding.UTF8, "application/json");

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
                token = tokens.First();
                return token;
            }
            else
            {
                Console.WriteLine("Request failed with status code: " + response.StatusCode);
                return response.StatusCode.ToString();
            }
        }
        catch(Exception){
            _logger.LogError("Could not retrieve inverter token");
            throw;
        }
    }

    public override void SetSettings()
    {
        throw new NotImplementedException();
    }
}
