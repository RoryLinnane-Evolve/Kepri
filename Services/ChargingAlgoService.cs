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
using Supabase;
using KepriAPI.Models.Tables;
using System.Globalization;

/// <summary>
/// This Currently only works for day rate/night rate energy plans
/// </summary>
public class ChargingAlgoService : IHostedService, IDisposable
{
    private readonly ILogger<ChargingAlgoService> _logger;
    private readonly Client _supabase;
    private readonly HttpClient _httpClient;
    private Timer _timer;

    public ChargingAlgoService(ILogger<ChargingAlgoService> logger, Client supabase)
    {
        _logger = logger;
        _supabase = supabase;
        HttpClientHandler handler = new(){
            ServerCertificateCustomValidationCallback = (z,x,c,v)=>{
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
        DateTime tenPM = new DateTime(now.Year, now.Month, now.Day, 22, 0, 0);
        if (now > tenPM)
        {
            tenPM = tenPM.AddDays(1);
        }
        TimeSpan initialDelay = tenPM - now;

        // Set up the timer to run ScheduleAll at 10 PM every night
        _timer = new Timer(async state => await ScheduleAll(), null, initialDelay, TimeSpan.FromHours(24));

        return Task.CompletedTask;
    }

    /// <summary>
    /// Schedules all actions for all inverters, runs daily at 10pm, the first signal will be sent to the inverters at 11pm
    /// </summary>
    /// <returns></returns>
    private async Task ScheduleAll()
    {
        var result = await _supabase.From<PVPlant>().Get();
        DateTime elevenPM = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 23, 0, 0);
        DateTime eightAMNextDay = new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day + 1, 8, 0, 0);

        result.Models.ForEach((x) =>
        {
            _logger.Log(LogLevel.Information, $"Scheduling charge and discharge tasks for {x.Id}-{x.Name}.");
            double forecastPower = GetForecastPowerForNextDay(x.SolcastResourceId, x.SolcastApiKey);
            double charge_percentage = GetDesiredSOC(forecastPower);


            //Figure out the times of the charge/discharge signals. 
            double? firstnightlyChargeDuration = 0.8 * x.BatteryCapacity / x.InverterCapacityAC;
            double? nightlyDischargeDuration = (charge_percentage - 9 * x.InverterCapacityAC) / (-2 * x.InverterCapacityAC);

            if (firstnightlyChargeDuration is not null && nightlyDischargeDuration is not null)
            {

                _ = ScheduleAction(elevenPM, () => SetTargetSOC(x, 100));
                _ = ScheduleAction(elevenPM + TimeSpan.FromHours((double)firstnightlyChargeDuration), () => SetTargetSOC(x, 0));
                _ = ScheduleAction(elevenPM + TimeSpan.FromHours((double)firstnightlyChargeDuration) + TimeSpan.FromHours((double)nightlyDischargeDuration), () => SetTargetSOC(x, charge_percentage));
                //Set battery to house and panels to grid !?!?!
            }
        });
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

    /// <summary>
    /// Sends a request to the inverter to set the target charge percentage to a certain level
    /// </summary>
    /// <param name="plant"></param>
    /// <param name="TargetSoc">The target charge percentage for the given plant</param>
    /// <returns></returns>
    private async Task SetTargetSOC(PVPlant plant, double TargetSoc)
    {
        string xsrf = GetToken("", "");

        StringContent content = new StringContent($"{{\"plantCodes\":\"{plant.PlantCodes}\",\"controlType\":1,\"targetSOC\":{TargetSoc},\"dispatchSwitch\":0,\"powerDispatch\":5000,\"requestID\":{DateTimeOffset.Now.ToUnixTimeSeconds()}}}", Encoding.UTF8, "application/json");
        content.Headers.Add("XSRF-TOKEN", xsrf);
        var response = await _httpClient.PostAsync($"https://{plant.IpAddress}:27200/rest/openapi/pvms/v1/vpp/chargeAndDischarge", content);
        if (response.IsSuccessStatusCode)
            _logger.LogInformation($"Successfully sent task to {plant.Name} to charge/discharge to {TargetSoc}.");
        else
            _logger.LogError($"Failed to send task to {plant.Name} to charge/discharge to {TargetSoc}.");

    }

    /// <summary>
    /// Gets the forecast power from the solcast api
    /// </summary>
    /// <param name="resourceId">The resource Id of the PV plant on solcast</param>
    /// <param name="solcast_api_key">The individual users api key for solcast</param>
    /// <returns></returns>
    public double GetForecastPowerForNextDay(string resourceId, string solcast_api_key)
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

    /// <summary>
    /// This method gets the xsrf token from the huawei fusion solar api needed to communicate with the huawei inverter
    /// </summary>
    /// <param name="userName">The username of the user, for the fusion solar platform</param>
    /// <param name="systemCode">the systemCode or passord of the user for the fusion solar platform</param>
    /// <returns></returns>
    private string GetToken(string userName, string systemCode)
    {

        var url = "https://eu5.fusionsolar.huawei.com/thirdData/login";
        var content = new StringContent($"{{\"userName\":\"{userName}\",\"systemCode\":\"{systemCode}\"}}", Encoding.UTF8, "application/json");

        var response = _httpClient.PostAsync(url, content).Result;

        if (response.IsSuccessStatusCode)
        {
            IEnumerable<string> tokens;
            response.Headers.TryGetValues("xsrf-token", out tokens);
            string token = tokens.First();
            return token;
        }
        else
        {
            Console.WriteLine("Request failed with status code: " + response.StatusCode);
            return response.StatusCode.ToString();
        }
    }

    /// <summary>
    /// This method calculates the desired battery percentage for when the day rate starts 
    /// </summary>
    /// <returns>the percentage the battery should charge to</returns>
    private double GetDesiredSOC(double forecastPower)
    {
        double charge_percentage;
        if (forecastPower > 40)
        {
            charge_percentage = 0;
        }
        else if (forecastPower < 40 & forecastPower > 35)
        {
            charge_percentage = 20;
        }
        else if (forecastPower < 35 & forecastPower > 30)
        {
            charge_percentage = 40;
        }
        else if (forecastPower < 30 & forecastPower > 25)
        {
            charge_percentage = 60;
        }
        else if (forecastPower < 25 & forecastPower > 20)
        {
            charge_percentage = 80;
        }
        else
        {
            charge_percentage = 100;
        }
        return charge_percentage;
    }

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
}