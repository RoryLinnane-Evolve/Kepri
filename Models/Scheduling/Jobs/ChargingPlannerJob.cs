using System.Data;
using System.Text;
using Azure;
using Dapper;
using KepriAPI.Models;
using KepriAPI.Models.Inverter.Requests;
using KepriAPI.Models.Inverter.Responses;
using KepriAPI.Models.Scheduling;
using KepriAPI.Models.Tables;
using KepriAPI.Models.Tables.PVPlant;
using KepriAPI.Services.Caching;
using KepriAPI.Services.Inverter.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGeneration.Utils;
using Newtonsoft.Json;
using NuGet.Protocol;
using Quartz;
using Quartz.Spi;
using Supabase;
using static KepriAPI.Models.Inverter.Requests.WorkingModeRequest;
using static KepriAPI.Utils;

namespace KepriAPI.Services.Inverter;

/// <summary>
/// This Currently only works for day rate/night rate energy plans
/// </summary>
public class ChargingPlannerJob : IJob
{
    private readonly ILogger<ChargingPlannerJob> _logger;
    private readonly Client _supabase;
    private readonly HttpClient _httpClient;
    private readonly IServiceProvider _serviceProvider;
    private readonly ISchedulerFactory _schedulerFactory;
    private readonly IConfiguration _configuration;
    private readonly IRedisCacheService _cache;
    public ChargingPlannerJob(
        ILogger<ChargingPlannerJob> logger,
        Supabase.Client supabase,
        IServiceProvider serviceProvider,
        ISchedulerFactory schedulerFactory,
        IConfiguration configuration,
        IRedisCacheService cache)
    {
        _logger = logger;
        _supabase = supabase;
        _serviceProvider = serviceProvider;
        _schedulerFactory = schedulerFactory;
        _configuration = configuration;
        _cache=cache;
        HttpClientHandler handler = new()
        {
            ServerCertificateCustomValidationCallback = (z, x, c, v) =>
            {
                _logger.LogInformation("SSL error from Inverter api bypassed");
                return true;
            }
        };
        _httpClient = new HttpClient(handler);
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
            
            

            _logger.Log(LogLevel.Information, "Scheduling charge and discharge tasks for {Id}-{Name}.", plant.Id, plant.Name);
            
            double clippedEnergy = GetClippedEnergy(plant);
            double targetForMorning = (double)plant.BatteryCapacity-clippedEnergy;//GetDesiredSOC(forecastPower, plant, forecast);
            double currentSoc = GetCurrentSOC(plant);
            
            // Get tasks from algorithm
            var nightlyTasks = GetChargeOrDischargeTasks(targetForMorning, currentSoc, plant);
            WorkingModeRequest workingMode = new(plant, InverterOperationMode.TOU,RedundantPVEPriority.FEEDTOGRID, nightlyTasks);

            string x = workingMode.ToJson();
            _logger.LogInformation(x);
            await SendSetWorkingModeTask(plant, workingMode);
        }
    }

    /// <summary>
    /// does all the fancy calculations to get the charge and discharge tasks with DateTimes too from the algorithm
    /// </summary>
    /// <param name="T">Target SOC for 8am</param>
    /// <param name="C">Current SOC at 11pm</param>
    /// <param name="plant">the specified plant for this operation</param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public List<ChargingAndDischargingTimeWindow> GetChargeOrDischargeTasks(double T, double C, PVPlant plant)
    {
        List<ChargingAndDischargingTimeWindow> tasks = new();
        if (plant.BatteryCapacity is null || plant.BatteryChargeRate is null || plant.BatteryDischargeRate is null)
            return tasks;

        double batteryCapacity = (double)plant.BatteryCapacity;
        double batteryChargeRate = (double)plant.BatteryChargeRate;
        double batteryDischargeRate = (double)plant.BatteryDischargeRate;

        double S_C = C < batteryCapacity / 2 ? batteryChargeRate : batteryDischargeRate;
        double S_D = C < batteryCapacity / 2 ? batteryDischargeRate : batteryChargeRate;

        double t_m = (T - C - 9*S_C) / (S_D - S_C);
        double t_2 = t_m / 2;
        double t_3 = (-t_m * S_D) / (2 * S_C);
        double t_4 = t_2;
        double t_5 = (9 - t_4 - t_3 - t_2) * (-((C + T) * (C + T)) + 2 * batteryCapacity * (C + T)) / (2 * batteryCapacity * batteryCapacity);
        double t_1 = 9 - t_5 - t_4 - t_3 - t_2;

        DateTime now = DateTime.Now;

        DateTime elevenPM = new DateTime(now.Year, now.Month, now.Day, 23, 0, 0);

        if (double.IsNaN(t_1) || double.IsNaN(t_3) || double.IsNaN(t_5))
            return tasks;
        DateTime eightAm = new DateTime(now.Year,now.Month, now.Day, 7,0,0);
        List<int> repeat = [(int)elevenPM.DayOfWeek, (int)elevenPM.AddDays(1).DayOfWeek];
        List<int> today = [(int)elevenPM.DayOfWeek];
        List<int> tomorrow = [(int)elevenPM.AddDays(1).DayOfWeek];
        
        if (C < batteryCapacity / 2)
        {
            if(t_1<1){
                tasks.Add(new(elevenPM.ToString("HH:mm"), elevenPM.AddHours(t_1).ToString("HH:mm"), "charge", today));
                tasks.Add(new(elevenPM.AddHours(t_1).ToString("HH:mm"), DateTime.Parse("23:59").ToString("HH:mm"), "discharge", today));
                tasks.Add(new(DateTime.Parse("00:00").ToString("HH:mm"), elevenPM.AddHours(t_1+t_2).ToString("HH:mm"), "discharge", tomorrow));
            }else{
                tasks.Add(new(elevenPM.ToString("HH:mm"), DateTime.Parse("23:59").ToString("HH:mm"), "charge", today));
                tasks.Add(new(DateTime.Parse("00:00").ToString("HH:mm"), elevenPM.AddHours(t_1).ToString("HH:mm"), "charge", tomorrow));
                tasks.Add(new(elevenPM.AddHours(t_1).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2).ToString("HH:mm"), "discharge", tomorrow));
            }

            tasks.Add(new(elevenPM.AddHours(t_1).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2).ToString("HH:mm"), "discharge", repeat));

            tasks.Add(new(elevenPM.AddHours(t_1+t_2).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2+t_3).ToString("HH:mm"), "charge", repeat));

            tasks.Add(new(elevenPM.AddHours(t_1+t_2+t_3).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2+t_3+t_4).ToString("HH:mm"), "discharge", repeat));

            if(t_5>0)
                tasks.Add(new(elevenPM.AddHours(t_1+t_2+t_3+t_4).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2+t_3+t_4+t_5).ToString("HH:mm"), "charge", repeat));
        }
        else
        {
            if(t_1<1){
                tasks.Add(new(elevenPM.ToString("HH:mm"), elevenPM.AddHours(t_1).ToString("HH:mm"), "discharge", today));
                tasks.Add(new(elevenPM.AddHours(t_1).ToString("HH:mm"), DateTime.Parse("23:59").ToString("HH:mm"), "charge", today));
                tasks.Add(new(DateTime.Parse("00:00").ToString("HH:mm"), elevenPM.AddHours(t_1+t_2).ToString("HH:mm"), "charge", tomorrow));

            }else{
                tasks.Add(new(elevenPM.ToString("HH:mm"), DateTime.Parse("23:59").ToString("HH:mm"), "discharge", today));
                tasks.Add(new(DateTime.Parse("00:00").ToString("HH:mm"), elevenPM.AddHours(t_1).ToString("HH:mm"), "discharge", tomorrow));
                tasks.Add(new(elevenPM.AddHours(t_1).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2).ToString("HH:mm"), "charge", tomorrow));
            }

            tasks.Add(new(elevenPM.AddHours(t_1+t_2).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2+t_3).ToString("HH:mm"), "discharge", tomorrow));

            tasks.Add(new(elevenPM.AddHours(t_1+t_2+t_3).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2+t_3+t_4).ToString("HH:mm"), "charge", tomorrow));

            if(t_5>0)
                tasks.Add(new(elevenPM.AddHours(t_1+t_2+t_3+t_4).ToString("HH:mm"), elevenPM.AddHours(t_1+t_2+t_3+t_4+t_5).ToString("HH:mm"), "discharge", tomorrow));
        }
        
        tasks.Add(new(DateTime.Parse("08:00").ToString("HH:mm"), DateTime.Parse("23:00").ToString("HH:mm"), "discharge", tomorrow));
        return tasks;
    }
    
    #endregion
    
    //This region contains all the write methods. whether its to the inverter or the db or otherwise
    #region Write
    /// <summary>
    /// Sends a request to the inverter to set the target charge percentage to a certain level
    /// </summary>
    /// <param name="plant">the plant you want the task to run on</param>
    /// <param name="task">The task you want to run on the plant</param>
    /// <returns></returns>
    // private async Task SendChargeOrDischargeTasks(PVPlant plant,DispatchChargeDischargeTask task)
    // {
    //     try
    //     {
    //         StringContent content = new StringContent(task.ToJson(), Encoding.UTF8, "application/json");
    //         string key = $"XSRF_{plant.Id}";

    //         string XSRFTOKEN = _cache.GetData<string>(key)!;
    //         if (XSRFTOKEN is null)
    //         {
    //             XSRFTOKEN = Utils.GetInverterToken(_configuration["CianLogin:userName"]!, _configuration["CianLogin:systemCode"]!, _httpClient);
    //             _cache.SetData(key, XSRFTOKEN);
    //         }
    //         content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
    //         var response =
    //             await _httpClient.PostAsync(
    //                 $"https://{plant.IpAddress}:27200/rest/openapi/pvms/v1/vpp/chargeAndDischarge", content);
    //         if (response.IsSuccessStatusCode)
    //             _logger.LogInformation(
    //                 $"Sent task to {plant.Id} : {plant.Name} to {Enum.GetName(typeof(JobType), task.tasks.FirstOrDefault().dispatchSwitch)} for {task.tasks.FirstOrDefault().dispatchTime} minutes.\nresponse: {response.Content.ReadAsStringAsync().Result}");
    //         else
    //             _logger.LogError(
    //                 $"Failed to send task to {plant.Id} : {plant.Name} to {Enum.GetName(typeof(JobType), task.tasks.FirstOrDefault().dispatchSwitch)} for {task.tasks.FirstOrDefault().dispatchTime} minutes.");
    //     }
    //     catch (Exception ex)
    //     {
    //         _logger.LogError(ex, $"Failed to send charge or discharge task to plant {plant.Id} : {plant.Name}.");
    //     }
    // }

    /// <summary>
    /// Sets the working mode of the inverter
    /// </summary>
    /// <param name="plant">the plant you want this workingmode to be applied to</param>
    /// <param name="workingMode">The workingmode you want to be applied to the given plant</param>
    private async Task SendSetWorkingModeTask(PVPlant plant, WorkingModeRequest workingMode){
        try{
            string key = $"XSRF_{plant.Id}";

            string XSRFTOKEN = _cache.GetData<string>(key)!;
            if (XSRFTOKEN is null)
            {
                XSRFTOKEN = Utils.GetInverterToken(_configuration["CianLogin:userName"]!, _configuration["CianLogin:systemCode"]!, _httpClient);
                _cache.SetData(key, XSRFTOKEN);
            }
            StringContent content = new StringContent(workingMode.ToJson(), Encoding.UTF8, "application/json");
            content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
            var response = await _httpClient.PostAsync($"https://{plant.IpAddress}:27200/rest/openapi/pvms/nbi/v1/control/battery/mode/async-task", content);
            if(!response.IsSuccessStatusCode){
                _logger.LogError($"Error when setting the` working mode of the inverter of plant {plant.Id} : {plant.Name}.\nHttpRequest returned a failure code: {response.Content.ReadAsStringAsync().Result}.");
                return;
            }
            _logger.LogInformation($"Set working mode of plant {plant.Id} : {plant.Name}. response: {response.Content.ReadAsStringAsync().Result}");
            
        } catch (Exception ex){
            _logger.LogError(ex, $"Error when setting the working mode of the inverter of plant {plant.Id} : {plant.Name}., ");
        }
    }
    #endregion

    //This region contains all the read methods. whether it's reading from the inverter or the db or otherwise
    #region Read
    /// <summary>
    /// Gets the forecast power from the solcast api
    /// </summary>
    /// <param name="resourceId">The resource Id of the PV plant on solcast</param>
    /// <param name="solcast_api_key">The individual users api key for solcast</param>
    /// <returns></returns>
    public double GetClippedEnergy(PVPlant plant)
    {
        try
        {

            double totalForecastEnergy = 0;
            var response = _httpClient.GetAsync($"https://api.solcast.com.au/rooftop_sites/{plant.SolcastResourceId}/forecasts?format=json&api_key={plant.SolcastApiKey}").Result;
            string json = response.Content.ReadAsStringAsync().Result;
            double clippedEnergy = 0;

            var _forecast = JsonConvert.DeserializeObject<SolcastForecast>(json);
            foreach (var f in _forecast.Forecasts)
            {
                //If its between 8am and 11pm
                if (f.PeriodEnd >= new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 0, 0).AddDays(1) &&
                f.PeriodEnd <= new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 0, 0).AddDays(2)){
                    totalForecastEnergy += f.PvEstimate * 0.5;
                    var clipPeriod = f.PvEstimate-plant.InverterCapacityAC;
                    if(clipPeriod > 0)
                        clippedEnergy += (double)clipPeriod * 0.5; 
                }
            }
            return clippedEnergy;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred when trying to get the Solcast forecast for the next day");
            return -1;
        }
    }

    /// <summary>
    /// This method calculates the desired battery percentage for when the day rate starts 
    /// </summary>
    /// <returns>the percentage the battery should charge to</returns>
    // public double GetDesiredSOC(double forecastPower, PVPlant plant, SolcastForecast forecast)
    // {
    //     // try
    //     // {
    //     //     dynamic result;
    //     //     var Now = DateTime.Now;
    //     //     using (var scope = _serviceProvider.CreateScope())
    //     //     {
    //     //         var _dbConnection = scope.ServiceProvider.GetRequiredService<IDbConnection>();
    //     //         result = _dbConnection.Query(
    //     //             @"
    //     //             SELECT AVG(load_power)*24 as total_usage
    //     //             FROM realtime_data 
    //     //             where plant_id = @plant_id
    //     //             LIMIT 2016
    //     //             ", 
    //     //             new {
    //     //                 plant_id=new Guid(plant.Id)
    //     //             }
    //     //         ).First();
    //     //     }
    //     //     if (result == null)
    //     //     {
    //     //         _logger.LogError("the database returned nothing when trying to get the target soc for 8am");
    //     //         return -1;
    //     //     }
    //     //     var totalHouseUsage = result.total_usage;
    //     //     var T = totalHouseUsage - forecastPower;
            
    //     //     return (T < 0) ? 0 : (T > (double)plant.BatteryCapacity!) ? (double)plant.BatteryCapacity : T;
            
            
    //     using (var scope = _serviceProvider.CreateScope())
    //     {
    //         var _dbConnection = scope.ServiceProvider.GetRequiredService<IDbConnection>();
    //         var avg_load = _dbConnection.Query(
    //             @"
    //             SELECT
    //                 DATE_TRUNC('hour', timestamp) + 
    //                     INTERVAL '30 minutes' * FLOOR(EXTRACT(MINUTE FROM timestamp) / 30) AS half_hour_segment,
    //                 AVG(load_power) AS avg_load_power
    //             FROM
    //                 realtime_data
    //             WHERE
    //                 timestamp BETWEEN '2025-04-06 00:00:00' AND '2025-04-07 00:00:00' AND plant_id=@plant_id
    //             GROUP BY
    //                 half_hour_segment
    //             ORDER BY
    //                 half_hour_segment;
    //             ", 
    //             new {
    //                 plant_id=new Guid(plant.Id)
    //             }
    //         );
    //         double clippedEnergy = 0;
    //         var now = DateTime.Now.AddHours(1);
    //         DateTime start = new DateTime(now.Year,now.Month, now.Day).AddDays(1);
    //         var end = start.AddHours(9);
    //         var next_day_forecast = forecast.Forecasts;
    //         List<Forecast> next_day = next_day_forecast;
            
    //     }
    //     return clippedEnergy;
    //     }

        
    
    

    /// <summary>
    /// Gets the current state of charge of the battery of the given plant
    /// </summary>
    /// <param name="plant"></param>
    /// <returns>The batteries state of charge in KWh</returns>
    public double GetCurrentSOC(PVPlant plant)
    {
        string key = $"XSRF_{plant.Id}";

        string XSRFTOKEN = _cache.GetData<string>(key)!;
        if (XSRFTOKEN is null)
        {
            XSRFTOKEN = Utils.GetInverterToken(_configuration["CianLogin:userName"]!, _configuration["CianLogin:systemCode"]!, _httpClient);
            _cache.SetData(key, XSRFTOKEN);
        }
        StringContent content = new StringContent($"{{\"plantCodes\":\"{plant.PlantCodes}\"}}", Encoding.UTF8, "application/json");
        content.Headers.Add("XSRF-TOKEN", XSRFTOKEN);
        var result = _httpClient.PostAsync($"https://{plant.IpAddress}:27200/rest/openapi/pvms/v1/vpp/plantRealtimeKpi", content).Result;
        if (!result.IsSuccessStatusCode)
            return -1;
        RealtimeAnalyticsV7Response? analytics = JsonConvert.DeserializeObject<RealtimeAnalyticsV7Response>(result.Content.ReadAsStringAsync().Result);

        if (analytics is not null)
            return analytics.data[0].dataItemMap.batterySOC * (double)plant.BatteryCapacity! / 100;
        else
            return -1;
    }
    #endregion
}