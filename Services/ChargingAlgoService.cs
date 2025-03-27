// File: ChargingAlgoService.cs
// Author: Rory Linnane
// Date: 13/02/2025
using System;
using System.Data;
using System.Globalization;
using System.Reactive.Concurrency;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Dapper;
using KepriAPI.Models;
using KepriAPI.Models.Inverter.Requests;
using KepriAPI.Models.Inverter.Responses;
using KepriAPI.Models.Scheduling;
using KepriAPI.Models.Tables;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using NuGet.Protocol;
using Solcast.Clients;
using Supabase;
using static KepriAPI.Utils;

namespace KepriAPI.Services;

/// <summary>
/// This Currently only works for day rate/night rate energy plans
/// </summary>
public class ChargingAlgoService : IHostedService, IDisposable
{
    private readonly ILogger<ChargingAlgoService> _logger;
    private readonly Client _supabase;
    private readonly HttpClient _httpClient;
    private Timer _timer;
    private readonly IServiceProvider _serviceProvider;
    public ChargingAlgoService(ILogger<ChargingAlgoService> logger, Client supabase, IDbConnection dbConnection, IServiceProvider serviceProvider)
    {
        _logger = logger;
        _supabase = supabase;
        _serviceProvider = serviceProvider;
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

    /// <summary>
    /// Starts the service obviously
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Charge and discharge algorithm service started.");

        // Calculate the initial delay until 10 PM tonight
        DateTime now = DateTime.Now;
        DateTime elevenPM = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 23, 0, 0);

        if (now > elevenPM)
        {
            elevenPM = elevenPM.AddDays(1);
        }
        TimeSpan initialDelay = elevenPM - now;

        // Set up the timer to run ScheduleAll at 10 PM every night
        _timer = new Timer(async state => await ScheduleAll(), null, initialDelay, TimeSpan.FromHours(24));

        return Task.CompletedTask;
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
        var result = await _supabase.From<PVPlant>().Get();

        DateTime elevenPM = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 23, 0, 0);

        DateTime eightAMNextDay = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, 8, 0, 0);

        foreach (var plant in result.Models)
        {
            if(plant is null)
                continue;
            _logger.Log(LogLevel.Information, $"Scheduling charge and discharge tasks for {plant.Id}-{plant.Name}.");

            //gets the forecast power for the next day for the plant x
            double forecastPower = GetForecastPowerForNextDay(plant.SolcastResourceId, plant.SolcastApiKey);

            //gets the target state of charge for 8am the next day/ whenever night rate ends
            double TargetForMorning = GetDesiredSOC(forecastPower);

            //gets the current state of charge
            double CurrentSoc = GetCurrentSOC(plant);
            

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
    IEnumerable<SchedulableChargeOrDischargeTask> GetChargeOrDischargeTasks(double T, double C, PVPlant plant){
        throw new Exception("HAHAAHHA");
        //return null;
    }


    /// <summary>
    /// Schedules an action to run at a specified time
    /// </summary>
    /// <param name="target">The time you want the action to run at</param>
    /// <param name="action">The action you want to run</param>
    /// <returns></returns>
    static async Task ScheduleAction(DateTime target, Action action)
    {
        DateTime now = DateTime.Now;

        if (target < now)
        {
            Console.WriteLine("Target time is in the past. Scheduling for the next day.");
            target = target.AddDays(1);
        }

        int delay = (int)(target - now).TotalMilliseconds;
        await Task.Delay(delay);
        action();
        Console.WriteLine($"Executed function at {DateTime.Now:HH:mm:ss}");
    }
    #endregion
    //This region contains all of the write methods. whether its to the inverter or the db or otherwise
    #region Write
    /// <summary>
    /// Sends a request to the inverter to set the target charge percentage to a certain level
    /// </summary>
    /// <param name="plant"></param>
    /// <param name="TargetSoc">The target charge percentage for the given plant</param>
    /// <returns></returns>
    private async Task SendChargeOrDischargeTasks(PVPlant plant, ChargeOrDischargeTask task)
    {
        string xsrf = GetInverterToken("", "", _httpClient);

        // StringContent content = new StringContent($"{{\"plantCodes\":\"{plant.PlantCodes}\",\"controlType\":1,\"targetSOC\":{TargetSoc},\"dispatchSwitch\":0,\"powerDispatch\":5000,\"requestID\":{DateTimeOffset.Now.ToUnixTimeSeconds()}}}", Encoding.UTF8, "application/json");
        // content.Headers.Add("XSRF-TOKEN", xsrf);
        // var response = await _httpClient.PostAsync($"https://{plant.IpAddress}:27200/rest/openapi/pvms/v1/vpp/chargeAndDischarge", content);
        // if (response.IsSuccessStatusCode)
        //     _logger.LogInformation($"Successfully sent task to {plant.Name} to charge/discharge to {TargetSoc}.");
        // else
        //     _logger.LogError($"Failed to send task to {plant.Name} to charge/discharge to {TargetSoc}.");
        StringContent content = new StringContent(task.ToJson(), Encoding.UTF8, "application/json");
        content.Headers.Add("XSRF-TOKEN", xsrf);
        var response = await _httpClient.PostAsync($"https://{plant.IpAddress}:27200/rest/openapi/pvms/v1/vpp/chargeAndDischarge", content);
    }
    #endregion

    //This region contains all of the read methods. whether its reading from the inverter or the db or otherwise
    #region Read
    /// <summary>
    /// Gets the forecast power from the solcast api
    /// </summary>
    /// <param name="resourceId">The resource Id of the PV plant on solcast</param>
    /// <param name="solcast_api_key">The individual users api key for solcast</param>
    /// <returns></returns>
    public double GetForecastPowerForNextDay(string resourceId, string solcast_api_key)
    {
        try
        {
            double totalForecastEnergy = 0;
            var response = _httpClient.GetAsync($"https://api.solcast.com.au/rooftop_sites/{resourceId}/forecasts?format=json&api_key={solcast_api_key}").Result;
            string json = response.Content.ReadAsStringAsync().Result;

            SolcastForecast forecast = JsonConvert.DeserializeObject<SolcastForecast>(json);
            foreach (var f in forecast.Forecasts)
            {
                //If its between 8am and 11pm
                if (f.PeriodEnd >= new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, 8, 30, 0) &&
                f.PeriodEnd <= new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, 23, 0, 0))
                    totalForecastEnergy += f.PvEstimate * 0.5;
            }
            return totalForecastEnergy;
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
    public double GetDesiredSOC(double forecastPower)
    {
        try
        {
            IEnumerable<dynamic> result;
            using (var scope = _serviceProvider.CreateScope())
            {
                var _dbConnection = scope.ServiceProvider.GetRequiredService<IDbConnection>();
                result = _dbConnection.Query(@"");
            }
            if (result == null)
            {
                _logger.LogError("the database returned nothing when trying to get the target soc for 8am");
                return -1;
            }
            var houseNeed = result.First();
            return (houseNeed - forecastPower);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error when getting the target state of charge for 8am");
            return -1;
        }
    }

    /// <summary>
    /// Gets the current state of charge of the battery of the given plant
    /// </summary>
    /// <param name="plant"></param>
    /// <returns>The batteries state of charge as a pecentage</returns>
    public double GetCurrentSOC(PVPlant plant)
    {
        StringContent content = new StringContent($"{{\"plantCodes\":\"{plant.PlantCodes}\"}}", Encoding.UTF8, "application/json");
        var result = _httpClient.PostAsync($"https://{plant.IpAddress}", content).Result;
        if (!result.IsSuccessStatusCode)
            return -1;
        RealtimeAnalyticsV7Response? analytics = JsonConvert.DeserializeObject<RealtimeAnalyticsV7Response>(result.Content.ReadAsStringAsync().Result);

        if (analytics is not null)
            return analytics.data[0].dataItemMap.batterySOC;
        else
            return -1;
    }
    #endregion
    // This region contains some of the inherited methods e.g. from IHostedService and IDisposable
    #region Inherited
    /// <summary>
    /// Stops the service
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Timed Hosted Service is stopping.");
        return Task.CompletedTask;
    }

    /// <summary>
    /// Method to dispose of the service safely because its IDisposable
    /// </summary>
    public void Dispose()
    {
        _httpClient.Dispose();
    }
    #endregion
}