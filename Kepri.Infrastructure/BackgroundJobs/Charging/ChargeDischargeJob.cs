using Kepri.Domain.Inverters;
using Kepri.Infrastructure;
using Kepri.Infrastructure.Caching;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NuGet.Protocol;
using Quartz;
using System.Text;



namespace Kepri.API.Services.Inverter.Jobs;


public class ChargeDischargeJob 
{
    private readonly ILogger<ChargeDischargeJob> _logger;
    private readonly HttpClient _httpClient;
    private readonly IRedisCacheService _cache;
    private readonly IConfiguration _configuration;
    public ChargeDischargeJob(ILogger<ChargeDischargeJob> logger, IRedisCacheService cache, IConfiguration configuration)
    {
        _logger = logger;
        _cache=cache;
        _configuration = configuration;
        HttpClientHandler handler = new()
        {
            ServerCertificateCustomValidationCallback = (z, x, c, v) => true
        };
        _httpClient = new HttpClient(handler);
    }
}