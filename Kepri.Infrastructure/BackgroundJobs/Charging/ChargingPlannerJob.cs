using System.Data;
using System.Text;
using Azure;
using Dapper;
using Kepri.API.Models;
using Kepri.Domain.Inverters;
using Kepri.API.Models.Tables;
using Kepri.API.Models.Tables.PVPlant;
using Kepri.API.Services.Inverter.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGeneration.Utils;
using Newtonsoft.Json;
using NuGet.Protocol;
using Quartz;
using Quartz.Spi;
using Supabase;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Kepri.Infrastructure.Caching;
using Kepri.Domain.Entities;
using Kepri.Infrastructure.Inverters.Huawei;
using System.Security.Cryptography;
using Kepri.Infrastructure.Inverters;

namespace Kepri.Infrastructure.Services.Inverter;

/// <summary>
/// This Currently only works for day rate/night rate energy plans
/// </summary>
public class ChargingPlannerJob : IJob
{
    private readonly ILogger<ChargingPlannerJob> _logger;
    private readonly Client _supabase;
    private readonly IServiceProvider _serviceProvider;
    private readonly ISchedulerFactory _schedulerFactory;
    private readonly IConfiguration _configuration;
    private readonly IRedisCacheService _cache;
    private readonly IInverterFactory _inverterFactory;
    public ChargingPlannerJob(
        ILogger<ChargingPlannerJob> logger,
        Supabase.Client supabase,
        IServiceProvider serviceProvider,
        ISchedulerFactory schedulerFactory,
        IConfiguration configuration,
        IRedisCacheService cache,
        IInverterFactory inverterFactory)
    {
        _logger = logger;
        _supabase = supabase;
        _serviceProvider = serviceProvider;
        _schedulerFactory = schedulerFactory;
        _configuration = configuration;
        _cache=cache;
        _inverterFactory = inverterFactory;        
    }

    public async Task Execute(IJobExecutionContext context)
    {
        _logger.LogInformation("Starting daily charge/discharge planning at {time}", DateTime.Now);
        await ScheduleAll();
    }

    //This region contains all of the scheduling methods that 
    #region Scheduling
    /// <summary>
    /// Schedules all actions for all inverters, runs daily at 10pm, the first signal will be sent to the inverters at 11pm
    /// </summary>
    /// <returns></returns>
    private async Task ScheduleAll()
    {
        //gets all the plants from supabase
        var scheduler = await _schedulerFactory.GetScheduler();
        var result = await _supabase.From<PVPlant>().Get();

        foreach (var plant in result.Models)
        {
            if (plant.IsNull()) continue;
            
            IInverter inverter = _inverterFactory.CreateInverter(plant);
            inverter.SetNightChargeDischargeJobs();
        }
    }
    
    #endregion
}