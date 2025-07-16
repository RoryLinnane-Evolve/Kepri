using System;
using Kepri.Domain.DBModels;
using Kepri.Domain.Entities;
using Kepri.Domain.Schemas.Requests;
using Kepri.Infrastructure.BackgroundJobs.Battery;
using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Extensions;
using Kepri.Infrastructure.GeoApify;
using Kepri.Infrastructure.Inverters;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Quartz;

namespace Kepri.Infrastructure.Services.PvPlants;

public class PvPlantService : IPvPlantService
{
    private readonly ILogger<PvPlantService> _logger;
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly KepriDBContext _dbContext;
    private readonly IInverterFactory _inverterFactory;
    private readonly QuartzDbContext _quartzDbContext;
    private readonly IScheduler _scheduler;
    private readonly IGeoApifyService _geoApifyService;
    public PvPlantService(
        ILogger<PvPlantService> logger, 
        IConfiguration configuration, 
        KepriDBContext dbContext, 
        IInverterFactory inverterFactory,
        QuartzDbContext quartzDbContext,
        IScheduler scheduler,
        IGeoApifyService geoApifyService)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = new HttpClient();
        _dbContext = dbContext;
        _inverterFactory = inverterFactory;
        _quartzDbContext = quartzDbContext;
        _scheduler=scheduler;
        _geoApifyService = geoApifyService;
    }

    public async Task<PvPlant> CreatePvPlant(CreatePVPlantRequest plant)
    {

        //Sets a new guid for the plant and the details
        var id = Guid.NewGuid();
        
        var newPlant = (PvPlant)plant;

        newPlant.Id=id;
        newPlant.LocationDescription = await _geoApifyService.GetLocationDescription(
            plant.Latitude, 
            plant.Longitude
        );

        newPlant.SolcastApiKey=plant.SolcastApiKey!.EncryptSecret();
        
        // Add the PV Plant to the context
        _dbContext.PvPlants.Add(newPlant);

        // Insert the plant now so it doesnt violate any foreign key constraint 
        // when trying to insert the inverter details.
        await _dbContext.SaveChangesAsync();
        
        // Add inverter-specific details based on InverterTypeId
        switch (plant.InverterTypeId)
        {
            case 1: // Huawei inverter
                if (!plant.HuaweiDetails!.IsNull())
                {
                    var huaweiDetails = new HuaweiDetail{
                        Id=id,
                        SystemCode=plant.HuaweiDetails.SystemCode.EncryptSecret(),
                        UserName = plant.HuaweiDetails.UserName.EncryptSecret(),
                        IpAddress = plant.HuaweiDetails.IpAddress.EncryptSecret(),
                        PlantCodes = plant.HuaweiDetails.PlantCodes
                    };
                    _dbContext.HuaweiDetails.Add(huaweiDetails);
                }
                break;
                
            case 2: // Solis inverter
                if (!plant.SolisDetails!.IsNull())
                {
                    var solisDetails = new SolisDetail{
                        Id=id,
                        SolisApiKey=plant.SolisDetails.SolisApiKey.EncryptSecret(),
                        SolisApiSecret = plant.SolisDetails.SolisApiSecret.EncryptSecret()
                    };
                    _dbContext.SolisDetails.Add(solisDetails);
                }
                break;
                
            default:
                throw new Exception($"Unsupported inverter type ID: {plant.InverterTypeId}");
        }
        
        // Save changes to the database
        await _dbContext.SaveChangesAsync();


        //turns the night rate start time to a cron expression
        var cronExpression = Utils.ToCronExpression(plant.NightRateStart);
        
        //fetches the triggers from the database
        var triggers = _quartzDbContext.QrtzCronTriggers.Where(x=>x.CronExpression==cronExpression);

        // if a trigger doesn't exist for this specific time, then add a new trigger for it.
        if(triggers.IsNullOrEmpty()){
            var job = JobBuilder.Create<ChargingPlannerJob>()
            .WithIdentity("night-charging")
            .Build();

            var trigger = TriggerBuilder.Create()
                .WithIdentity($"night-charging-trigger")
                .StartNow()
                .WithSchedule(
                    CronScheduleBuilder.DailyAtHourAndMinute(
                        newPlant.NightRateStart.Hour, 
                        newPlant.NightRateStart.Minute
                    )
                )
            .Build();

            await _scheduler.ScheduleJob(job,trigger);
        }

        return newPlant;
    }

    public void DeletePvPlant(Guid plantId)
    {
        throw new NotImplementedException();
    }

    public PVPlant GetPvPlant(Guid plantId)
    {
        throw new NotImplementedException();
    }

    public IEnumerable<PVPlant> GetPvPlantsByInstallerId(Guid installerId)
    {
        throw new NotImplementedException();
    }

    public void UpdatePvPlant(UpdatePVPlantRequest plant)
    {
        throw new NotImplementedException();
    }
}
