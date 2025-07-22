using Microsoft.EntityFrameworkCore;
using Quartz;
using Microsoft.Extensions.Logging;
using Kepri.Infrastructure.Inverters;
using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Inverters.GenericModels;

namespace Kepri.Infrastructure.BackgroundJobs.Battery;

/// <summary>
/// This Currently only works for day rate/night rate energy plans
/// </summary>
public class ChargingPlannerJob : IJob
{
    private readonly ILogger<ChargingPlannerJob> _logger;
    private readonly IInverterFactory _inverterFactory;
    private readonly KepriDBContext _dbContext;
    public ChargingPlannerJob(
        ILogger<ChargingPlannerJob> logger,
        IInverterFactory inverterFactory,
        KepriDBContext dbContext)
    {
        _logger = logger;
        _inverterFactory = inverterFactory;
        _dbContext = dbContext;
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Starting daily charge/discharge planning.");
        TimeOnly time = TimeOnly.FromDateTime(DateTime.Parse((string)context.JobDetail.JobDataMap.Get("time")));
        var result = await _dbContext.PvPlants.Where(x=>x.NightRateStart==time).ToListAsync();

        foreach (var plant in result)
        {
            if (plant.IsNull()) continue;
            
            IInverter inverter = _inverterFactory.CreateInverter(plant);
            inverter.SetNightChargeDischargeJobs();
        }
    }
}