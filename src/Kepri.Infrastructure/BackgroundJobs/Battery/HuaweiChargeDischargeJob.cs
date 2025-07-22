using Kepri.Domain.DBModels;
using Kepri.Infrastructure.Inverters;
using Kepri.Infrastructure.Inverters.Huawei;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using Quartz;

namespace Kepri.Infrastructure.BackgroundJobs.Battery;


public class HuaweiChargeDischargeJob(
    ILogger<HuaweiChargeDischargeJob> logger,
    IInverterFactory inverterFactory)
    : IJob
{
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
            var inverter = (HuaweiInverter)inverterFactory.CreateInverter(plant!, details!);

            _ = inverter.SendDispatchTask(taskJson);

            
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error executing charge/discharge job");
        }
    }
}