// File: ChargingAlgoService.cs
// Author: Rory Linnane
// Date: 13/02/2025

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using KepriAPI.Models;
using Solcast.Clients;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public class ChargingAlgoService : IHostedService, IDisposable
{
    private readonly ILogger<ChargingAlgoService> _logger;
    //private readonly KepriAPIDbContext _context;
    private readonly HttpClient _httpClient;
    private Timer _timer1;
    private Timer _timer2;

    public ChargingAlgoService(ILogger<ChargingAlgoService> logger)
    {
        _logger = logger;
        //_context = context;
        _httpClient = new HttpClient();
    }

    /// <summary>
    /// Starts the service obviously
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task StartAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Timed Hosted Service running.");

        //ScheduleTask(23, 0, Charge, ref _timer1); // Schedule Charge at 23:00
        ScheduleTask(8, 0, Sell, ref _timer2); // Schedule Sell at 08:00

        return Task.CompletedTask;
    }

    /// <summary>
    /// Schedules the task for a specific time of day
    /// </summary>
    /// <param name="hour"></param>
    /// <param name="minute"></param>
    /// <param name="callback"></param>
    /// <param name="timer"></param>
    private void ScheduleTask(int hour, int minute, TimerCallback callback, ref Timer timer)
    {
        var now = DateTime.Now;
        var scheduledTime = new DateTime(now.Year, now.Month, now.Day, hour, minute, 0);
        if (now > scheduledTime)
        {
            scheduledTime = scheduledTime.AddDays(1);
        }
        var initialDelay = scheduledTime - now;
        timer = new Timer(callback, null, initialDelay, TimeSpan.FromHours(24)); // Run every 24 hours
    }

    // / <summary>
    // / Calculates the optimal amount to charge then sends a message to the inverter to charge to that amount 
    // / </summary>
    // / <param name="state"></param>
    // private async void Charge(object state)
    // {
    //     _logger.LogInformation("Calculating optimal charge for all solar systems");
    //     var panelSystems = await _context.PanelSystems.ToListAsync();
    //     foreach (var panelSystem in panelSystems)
    //     {

    //         //Find the optimal amount to charge the battery based on solcast forecast
    //         //e.g solcast forecast 4kwh, battery capacity 10kwh, charge 6kwh

    //         //I hit the limit on requests to the solcast api so I'm using a local file for now
    //         double percentNeeded = (panelSystem.CapacityKw - GetForecastPowerForNextDay(resourceId: "", solcast_api_key: "")) / panelSystem.CapacityKw;

    //         /*
    //         **** SEND THE MESSAGE TO THE INVERTER TO CHARGE THE BATTERY ****
    //         */
    //         var message = new HttpRequestMessage(HttpMethod.Post, "http://");
    //         message.Content = new StringContent($"", Encoding.UTF8, "application/json");
    //         await _httpClient.SendAsync(
    //             message
    //         );
    //     }
    // }

    /// <summary>
    /// Gets the forecast power from the solcast api 
    /// </summary>
    /// <param name="resourceId">The resource Id of the PV plant on solcast</param>
    /// <param name="solcast_api_key">The individual users api key for solcast</param>
    /// <returns></returns>
    // public double GetForecastPowerForNextDay(string resourceId, string solcast_api_key)
    // {
    //     double totalForecastEnergy = 0;
    //     var response = _httpClient.GetAsync($"https://api.solcast.com.au/rooftop_sites/{resourceId}/forecasts?format=json&api_key={solcast_api_key}").Result;
    //     string json = File.ReadAllText("../");//response.Content.ReadAsStringAsync().Result;

    //     SolcastForecast forecast = JsonConvert.DeserializeObject<SolcastForecast>(json);
    //     foreach (var f in forecast.Forecasts)
    //     {

    //         //If its between 8am and 11pm
    //         if (f.PeriodEnd >= new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, 8, 30, 0) &&
    //         f.PeriodEnd <= new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, 23, 0, 0))
    //             totalForecastEnergy += f.PvEstimate * 0.5;
    //     }
    //     return totalForecastEnergy;
    // }

    /// <summary>
    /// Gets the XSRF TOKEN from the fusionsolar server
    /// </summary>
    /// <returns></returns>


    /// <summary>
    /// Method that sends a signal to the inverter to discharge the battery back to the grid
    /// </summary>
    /// <param name="state"></param>
    private async void Sell(object state)
    {
        throw new NotImplementedException();
        //Nothing for now
    }

    /// <summary>
    /// Stops the service
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Timed Hosted Service is stopping.");
        _timer1?.Change(Timeout.Infinite, 0);
        _timer2?.Change(Timeout.Infinite, 0);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Method to dispose of the service safely because its IDisposable
    /// </summary>
    public void Dispose()
    {
        _timer1?.Dispose();
        _timer2?.Dispose();
    }
}
