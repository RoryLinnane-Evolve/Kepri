using KepriAPI.Models.Inverter.Requests;
using KepriAPI.Services.Caching;
using Newtonsoft.Json;
using NuGet.Protocol;
using Quartz;
using System.Text;
using static KepriAPI.Utils;


namespace KepriAPI.Services.Inverter.Jobs;


public class ChargeDischargeJob : IJob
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
    
    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            // Extract job data
            var dataMap = context.JobDetail.JobDataMap;
            string plantId = dataMap.GetString("plantId");
            string plantName = dataMap.GetString("plantName");
            string ipAddress = dataMap.GetString("ipAddress");
            string taskJson = dataMap.GetString("taskJson");

            string xsrf = GetInverterToken("gerAPI", "Huawei2022", _httpClient);
            ChargeOrDischargeTask task ;
            try{
                task = JsonConvert.DeserializeObject<ChargeOrDischargeTask>(taskJson);
            }catch(Exception ex)
            {
                task=new();
            }
            // Send request to inverter
            StringContent content = new StringContent(taskJson, Encoding.UTF8, "application/json");
            string key = $"XSRF_{plantId}";
            string XSRFTOKEN = _cache.GetData<string>(key)!;
            if (XSRFTOKEN is null)
            {
                XSRFTOKEN = GetInverterToken(_configuration["CianLogin:userName"]!, _configuration["CianLogin:systemCode"]!, _httpClient);
                _cache.SetData(key, XSRFTOKEN);
            }
            content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
            
            var response = await _httpClient.PostAsync(
                $"https://{ipAddress}:27200/rest/openapi/pvms/nbi/v2/control/charge-and-discharge/async-task", 
                content
            );
            
            if (response.IsSuccessStatusCode)
                _logger.LogInformation(
                    $"Sent task to {plantId}  to {Enum.GetName(typeof(JobType), task.tasks.FirstOrDefault().dispatchSwitch)} for {task.tasks.FirstOrDefault().dispatchTime} minutes.");
            else
                _logger.LogError(
                    $"Failed to send task to {plantId} to {Enum.GetName(typeof(JobType), task.tasks.FirstOrDefault().dispatchSwitch)} for {task.tasks.FirstOrDefault().dispatchTime} minutes.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing charge/discharge job");
        }
    }
}