using Kepri.Domain.DBModels;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure.Extensions;
using Kepri.Infrastructure.Inverters;
using Kepri.Infrastructure.Inverters.Huawei;
using Kepri.Infrastructure.Inverters.Solis;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using NuGet.Protocol;
using Quartz;
using Quartz.Util;
using System.Text;


namespace Kepri.Infrastructure.BackgroundJobs.Battery;


public class HuaweiChargeDischargeJob : IJob
{
    private readonly ILogger<HuaweiChargeDischargeJob> _logger;
    private readonly HttpClient _httpClient;
    private readonly IInverterFactory _inverterFactory;
    public HuaweiChargeDischargeJob(
        ILogger<HuaweiChargeDischargeJob> logger,
        IInverterFactory inverterFactory)
    {
        _logger = logger;
        HttpClientHandler handler = new()
        {
            ServerCertificateCustomValidationCallback = (z, x, c, v) => true
        };
        _httpClient = new HttpClient(handler);
        _inverterFactory = inverterFactory;
    }
    
    public async Task Execute(IJobExecutionContext context)
    {
        try
        {
            string? detailsJson = context.JobDetail.JobDataMap.GetString("details");
            string? taskJson = context.JobDetail.JobDataMap.GetString("task");
            string? PlantJson = context.JobDetail.JobDataMap.GetString("plant");
            

            if(string.IsNullOrEmpty(detailsJson) || string.IsNullOrEmpty(taskJson) || string.IsNullOrEmpty(PlantJson)){
                throw new Exception($"Job details were null when trying to execute the HuaweiChargeDischargeJob.");
            }
            
            var details = JsonConvert.DeserializeObject<HuaweiDetail>(detailsJson);
            var plant = JsonConvert.DeserializeObject<PvPlant>(PlantJson);
            var inverter = (HuaweiInverter)_inverterFactory.CreateInverter(plant!, details!);

            inverter.SendDispatchTask(taskJson);

            
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing charge/discharge job");
        }
    }
}