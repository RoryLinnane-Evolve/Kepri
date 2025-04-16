using System;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Azure.Core;
using Kepri.Domain.Entities;
using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure.Inverters.GenericModels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NuGet.Protocol;

namespace Kepri.Infrastructure.Inverters.Solis;

public class SolisInverter : BaseInverter, IInverter
{
    public SolisInverter(
        PVPlant plant, 
        IRedisCacheService cache, 
        ILogger logger, 
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory) 
    : base(plant, cache, logger, configuration, httpClientFactory)
    {
        
    }

    public override double GetCurrentSoc()
    {
        throw new NotImplementedException();
        // try{
        //     string url = $"https://{BasePlant.IpAddress}/v1/api/stationDetail";
        //     var request = new HttpRequestMessage(HttpMethod.Post, $"https://{BasePlant.IpAddress}/v1/api/stationDetail");
        //     var date = DateTime.UtcNow.ToString("ddd, d MMM yyyy HH:mm:ss 'GMT'");
        //     var content = new{
        //         id=BasePlant.PlantCodes
        //     };
        //     string contentString = content.ToJson();
        //     request.Content = new StringContent(contentString);
        //     request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse("application/json;charset=UTF-8");
        //     var contentMd5 = Convert.ToBase64String(MD5.HashData(Encoding.UTF8.GetBytes(contentString)));
        //     var hmacSha1 = new HMACSHA1(Encoding.UTF8.GetBytes(inverterConfig.SolisAPISecret));
        //     var param = $"POST\n{contentMd5}\napplication/json\n{date}\n{url}";
        //     var sign = Convert.ToBase64String(hmacSha1.ComputeHash(Encoding.UTF8.GetBytes(param)));
        //     var auth = $"API {inverterConfig.SolisAPIKey}:{sign}";

        // }catch(Exception ex){
        //     _logger.LogError(ex, "Could not get the current battery SOC of the Solis system: {Id}, {Name}", BasePlant.Id, BasePlant.Name);
        // }
    }

    public override string GetInverterToken()
    {
        throw new NotImplementedException();
    }

    public override Task<RealTimeData> GetRealTimeData()
    {
        throw new NotImplementedException();
    }

    public override void SetNightChargeDischargeJobs()
    {
        throw new NotImplementedException();
    }

    public override void SetSettings()
    {
        throw new NotImplementedException();
    }
}
