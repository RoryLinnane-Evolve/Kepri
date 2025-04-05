using KepriAPI.Models.Inverter.Requests;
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

    public ChargeDischargeJob(ILogger<ChargeDischargeJob> logger)
    {
        _logger = logger;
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

            // Deserialize the task
            var task = JsonConvert.DeserializeObject<ChargeOrDischargeTask>(taskJson);
            
            // Get inverter token
            //string xsrf = GetInverterToken("gerAPI", "Huawei2022", _httpClient);

            // Send request to inverter
            StringContent content = new StringContent(task.ToJson(), Encoding.UTF8, "application/json");
            //content.Headers.Add("XSRF-TOKEN", xsrf);
            
            // var response = await _httpClient.PostAsync(
            //     $"https://{ipAddress}:27200/rest/openapi/pvms/v1/vpp/chargeAndDischarge", 
            //     content
            // );
            
            // if (response.IsSuccessStatusCode)
                _logger.LogInformation(
                    $"Sent task to {plantId} : {plantName} to {Enum.GetName(typeof(JobType), task.GetTask().dispatchSwitch)} for {task.GetTask().dispatchTime} minutes.");
            // else
                // _logger.LogError(
                //     $"Failed to send task to {plantId} : {plantName} to {Enum.GetName(typeof(JobType), task.GetTask().dispatchSwitch)} for {task.GetTask().dispatchTime} minutes. Response: hahah");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing charge/discharge job");
        }
    }
}