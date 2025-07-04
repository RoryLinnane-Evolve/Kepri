using System;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Kepri.Domain.DBModels;
using Kepri.Domain.Schemas.Requests;
using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure.Extensions;
using Kepri.Infrastructure.Inverters.GenericModels;
using Kepri.Infrastructure.Inverters.Solis.Requests;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace Kepri.Infrastructure.Inverters.Solis;

public class SolisInverter : BaseInverter, IInverter
{
    public SolisDetail details { get; private set; }
    public SolisInverter(
        PvPlant plant,
        IRedisCacheService cache, 
        ILogger logger, 
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        SolisDetail _details) 
    : base(plant, cache, logger, configuration, httpClientFactory)
    {
        details = _details;
        _httpClient.BaseAddress=new Uri("https://www.soliscloud.com:13333");
    }

    public  SolisInverter(
        PvPlant plant,
        IRedisCacheService cache, 
        ILogger logger, 
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        CreateSolisDetails _details) 
    : base(plant, cache, logger, configuration, httpClientFactory)
    {
        details=new(){
            SolisApiKey=_details.SolisApiKey,
            SolisApiSecret=_details.SolisApiSecret
        };
        var x = Post<InverterInfo>(1,"userStationList", new UserStationListRequest(1, 1)).Result;
        SolisDetail newDetails = new(){
            Id=new Guid(),
            SolisApiKey=_details.SolisApiKey,
            SolisApiSecret=_details.SolisApiSecret,
            StationId=x.stationId.ToString(),
            InverterSerialNumber=x.sn
        };
        _httpClient.BaseAddress=new Uri("https://www.soliscloud.com:13333");
    }

    public override async Task<double> GetCurrentSoc()
    {
        var result = await StationDetails(details.StationId);
        return result.BatteryPercent;
    }
    
    public override async Task<RealtimeDatum> GetRealTimeData()
    {
        var result = await StationDetails(details.StationId);
        return new(){
            PlantId = BasePlant.Id,
            Timestamp=DateTime.Now,
            BatteryDod=100,
            BatterySoc=result.BatteryPercent,
            LoadPower = result.FamilyLoadPower,
            MeterPower=result.Psum,
            BatteryPower=result.BatteryPower,
            PvPower=result.Power,
            DayIncome = result.DayIncome
        };
    }

    public override void SetNightChargeDischargeJobs()
    {
        var tasks = GetNightlyTasks();
        
    }

    public override void SetSettings()
    {
        throw new NotImplementedException();
    }

#region HELPERS

    private async Task<T?> Post<T>(int apiVersion, string resource, object body){
        var content = JsonConvert.SerializeObject(body);
        var response = await Post($"/v{apiVersion}/api/{resource}", content);
        if (!string.IsNullOrEmpty(response))
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deserializing inverter response: {R}", response);
            }
        }

        _logger.LogError("No response data returned from Solis API: Resource={R} Body={B}", resource, body);
        return default;
    }
    
    /// <summary>
    /// Sends the message to the inverter through soliscloud
    /// </summary>
    /// <param name="url"></param>
    /// <param name="content"></param>
    /// <returns></returns>
    private async Task<string> Post(string url, string content){
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url);
            var date = DateTime.UtcNow.ToString("ddd, d MMM yyyy HH:mm:ss 'GMT'");

            request.Content = new StringContent(content);
            request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/json;charset=UTF-8");

            var contentMd5 = Convert.ToBase64String(MD5.HashData(Encoding.UTF8.GetBytes(content)));
            var hmacSha1 = new HMACSHA1(Encoding.UTF8.GetBytes(details.SolisApiSecret.DecryptSecret()));
            var param = $"POST\n{contentMd5}\napplication/json\n{date}\n{url}";
            var sign = Convert.ToBase64String(hmacSha1.ComputeHash(Encoding.UTF8.GetBytes(param)));
            var auth = $"API {details.SolisApiKey.DecryptSecret()}:{sign}";

            request.Headers.Add("Time", date);
            request.Headers.Add("Authorization", auth);
            request.Headers.Add("User-Agent", "Kepri/v0" );
            request.Content.Headers.Add("Content-Md5", contentMd5);

            var result = await _httpClient.SendAsync(request);

            result.EnsureSuccessStatusCode();

            //_logger.LogDebug("Posted request to SolisCloud: {U} {C}", url, content);

            return await result.Content.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting request to SolisCloud: {U} {C}", url, content);
        }

        return string.Empty;
    }

     /// <summary>
    /// Send the actual control request to the inverter. 
    /// </summary>
    /// <param name="cmdId"></param>
    /// <param name="value"></param>
    /// <param name="simulateOnly"></param>
    /// <param name="validatePersistence">If true, will read the value after the update to check it persisted correctly</param>
    private async Task SendControlRequest(ECommandIDs cmdId, string value, bool simulateOnly, bool validatePersistence = true)
    {

        var requestBody = new
        {
            inverterSn = details.InverterSerialNumber,
            cid = (int)cmdId,
            value
        };
        
        if (simulateOnly)
        {
            _logger.LogInformation("Simulated inverter control request: {B}", requestBody);
        }
        else
        {
            // Wait gradually longer and longer
            int[] backoffRetryDelays = [50, 200, 500, 1000, 5000];
            
            for (var attempt = 0; attempt < backoffRetryDelays.Length; attempt++)
            {
                // Actually write it. 
                await Post<object>(2, "control", requestBody);

                if (validatePersistence)
                {
                    // Give it a chance to persist.
                    await Task.Delay(backoffRetryDelays[attempt]);

                    // Now try and read it back
                    var result = await ReadControlState(cmdId);

                    if (result == value)
                    {
                        if (attempt > 0)
                            _logger.LogInformation("Control request (CID: {C}, Value: {V}) succeeded on retry {A}",
                                cmdId, value, attempt);
                        return; // Success
                    }

                    _logger.LogWarning("Inverter control request did not stick: CID: {C}, Value: {V} (attempt: {A})",
                        cmdId, value, attempt);
                }
            }
        }
    }

    public async Task<SolisDetail> GetInverterDetails(){
        var stationList = await UserStationList(1,1);
        var stationDetails = await StationDetails(stationList[0].id);
        return new(){
            Id = Guid.NewGuid(),
            SolisApiKey=details.SolisApiKey,
            SolisApiSecret=details.SolisApiSecret,
            //InverterSerialNumber=stationDetails.S
        };
    }

        /// <summary>
    /// Reads the state of a particular CID
    /// </summary>
    /// <param name="cid"></param>
    private async Task<string?> ReadControlState(ECommandIDs cid)
    {
        var result = await Post<AtReadResponse>(2, "atRead",
            new { inverterSn = details.InverterSerialNumber, cid });

        if (result?.data != null && !string.IsNullOrEmpty(result.data.msg))
        {
            if (result.data.msg != "ERROR")
            {
                return result.data.msg;
            }

            _logger.LogWarning("ERROR reading control state (CID = {C})", cid);
        }
        else
            _logger.LogWarning("No data returned reading control state (CID = {C})", cid);

        return null;
    }

    /// <summary>
    /// Gets a list of the stations in this users account.
    /// </summary>
    /// <param name="pageNo"></param>
    /// <param name="pageSize"></param>
    /// <returns></returns>
    private async Task<IReadOnlyList<UserStation>> UserStationList(int pageNo, int pageSize){
        var result = await Post<ListResponse<UserStation>>(1,"userStationList", new UserStationListRequest(pageNo, pageSize));
        if(result != null)
            return result.data.page.records;

        return [];
    }

    /// <summary>
    /// Gets the details of the station with the station id provided
    /// </summary>
    /// <param name="stationCode"></param>
    /// <returns></returns>
    private async Task<StationDetails> StationDetails(string stationCode){
        var result = await Post<StationDetails>(1,"stationDetail", new { id= stationCode });
        if (result != null)
            return result;
        
        return default!;
    }
    
    /// <summary>
    /// Gets the inverter list with the inverter serial.
    /// </summary>
    /// <param name="pageNo"></param>
    /// <param name="pageSize"></param>
    /// <param name="stationId"></param>
    /// <returns></returns>
    private async Task<IReadOnlyList<Inverter>> InverterList(int pageNo, int pageSize, int? stationId)
    {
        // var result = await Post<Inverter>(1,"inverterList", new InverterListRequest(pageNo, pageSize, stationId));
        // if( result != null )
        //     return result.data.page.records;
        return [];
    }
#endregion
}

