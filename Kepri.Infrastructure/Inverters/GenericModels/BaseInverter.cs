using System;
using Kepri.Domain.Entities;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure.Inverters.Huawei;
using Kepri.Infrastructure.Solcast;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;

namespace Kepri.Infrastructure.Inverters.GenericModels;


public abstract class BaseInverter : IInverter
{
    public PVPlant BasePlant {get; set;}
    protected readonly HttpClient _httpClient;
    protected readonly ILogger _logger;
    protected readonly IRedisCacheService _cache;
    protected readonly IConfiguration _configuration;
    public BaseInverter(PVPlant plant, IRedisCacheService cache, ILogger logger, IConfiguration configuration, IHttpClientFactory httpClientFactory){
        BasePlant = plant;
        _httpClient = httpClientFactory.CreateClient("InverterClient");
        _cache=cache;
        _logger=logger;
        _configuration = configuration;
    }

    public abstract Task<RealTimeData> GetRealTimeData();

    /// <summary>
    /// does all the fancy calculations to get the charge and discharge tasks 
    /// with DateTimes too from the algorithm and
    /// </summary>
    /// <returns>generic timeslots for the charge and discharge jobs</returns>
    protected IEnumerable<GenericChargeOrDischargeTask> GetNightlyTasks(){
        List<GenericChargeOrDischargeTask> tasks = new();
        if (BasePlant.BatteryCapacity is null || BasePlant.BatteryChargeRate is null || BasePlant.BatteryDischargeRate is null)
            return tasks;
        double C = GetCurrentSoc();
        double T = GetTargetSOC();
        double batteryCapacity = (double)BasePlant.BatteryCapacity;
        double batteryChargeRate = (double)BasePlant.BatteryChargeRate;
        double batteryDischargeRate = (double)BasePlant.BatteryDischargeRate;
        
        double S_C = C < batteryCapacity / 2 ? batteryChargeRate : batteryDischargeRate;
        double S_D = C < batteryCapacity / 2 ? batteryDischargeRate : batteryChargeRate;

        double t_m = (T - C - 9*S_C) / (S_D - S_C);
        double t_2 = t_m / 2;
        double t_3 = -t_m * S_D / (2 * S_C);
        double t_4 = t_2;
        double t_5 = (9 - t_4 - t_3 - t_2) * (-((C + T) * (C + T)) + 2 * batteryCapacity * (C + T)) / (2 * batteryCapacity * batteryCapacity);
        double t_1 = 9 - t_5 - t_4 - t_3 - t_2;

        DateTime now = DateTime.Now;

        DateTime twelvePM = new DateTime(now.Year, now.Month, now.Day, 0, 0, 0).AddDays(1);

        if (double.IsNaN(t_1) || double.IsNaN(t_3) || double.IsNaN(t_5))
            return tasks;
        DateTime eightAm = new DateTime(now.Year,now.Month, now.Day, 7,0,0);
        
        if (C < batteryCapacity / 2)
        {
        
            tasks.Add(
                new(
                    twelvePM, 
                    twelvePM.AddHours(t_1), 
                    EJobType.CHARGE
                )
            );

            tasks.Add(
                new(
                    twelvePM.AddHours(t_1), 
                    twelvePM.AddHours(t_1+t_2), 
                    EJobType.DISCHARGE                    
                )
            );

            tasks.Add(
                new(
                    twelvePM.AddHours(t_1+t_2), 
                    twelvePM.AddHours(t_1+t_2+t_3), 
                    EJobType.CHARGE                    
                )
            );

            tasks.Add(
                new(
                    twelvePM.AddHours(t_1+t_2+t_3), 
                    twelvePM.AddHours(t_1+t_2+t_3+t_4), 
                    EJobType.DISCHARGE                     
                )
            );

            if(t_5>0)
                tasks.Add(
                    new(
                        twelvePM.AddHours(t_1+t_2+t_3+t_4), 
                        twelvePM.AddHours(t_1+t_2+t_3+t_4+t_5), 
                        EJobType.CHARGE                        
                    )
                );
        }
        else
        {
        
            tasks.Add(
                new(
                    twelvePM, 
                    twelvePM.AddHours(t_1), 
                    EJobType.DISCHARGE 
                )
            );
            
            tasks.Add(
                new(
                    twelvePM.AddHours(t_1), 
                    twelvePM.AddHours(t_1+t_2), 
                    EJobType.CHARGE
                )
            );

            tasks.Add(
                new(
                    twelvePM.AddHours(t_1+t_2), 
                    twelvePM.AddHours(t_1+t_2+t_3), 
                    EJobType.DISCHARGE 
                )
            );

            tasks.Add(
                new(
                    twelvePM.AddHours(t_1+t_2+t_3), 
                    twelvePM.AddHours(t_1+t_2+t_3+t_4), 
                    EJobType.CHARGE
                )
            );

            if(t_5>0)
                tasks.Add(
                    new(
                        twelvePM.AddHours(t_1+t_2+t_3+t_4), 
                        twelvePM.AddHours(t_1+t_2+t_3+t_4+t_5), 
                        EJobType.DISCHARGE 
                    )
                );
        }
        
        tasks.Add(
            new(
                twelvePM.AddHours(9), 
                twelvePM.AddMinutes(1439), 
                EJobType.DISCHARGE 
            )
        );
        return tasks;
    }

    protected double GetTargetSOC(){
        try
        {

            double totalForecastEnergy = 0;
            var response = _httpClient.GetAsync($"https://api.solcast.com.au/rooftop_sites/{BasePlant.SolcastResourceId}/forecasts?format=json&api_key={BasePlant.SolcastApiKey}").Result;
            string json = response.Content.ReadAsStringAsync().Result;
            double clippedEnergy = 0;

            var _forecast = JsonConvert.DeserializeObject<SolcastForecast>(json);
            if(_forecast is null)
            {
                _logger.LogInformation("Could not retrieve solcast forecast. for {plantId}", BasePlant.Id);
                return (double)BasePlant.BatteryCapacity!*0.85;
            }
            foreach (var f in _forecast.Forecasts)
            {
                //If its between 8am and 11pm
                if (f.PeriodEnd >= new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 0, 0).AddDays(1) &&
                f.PeriodEnd <= new DateTime(DateTime.Now.Year, DateTime.Now.Month, DateTime.Now.Day, 0, 0, 0).AddDays(2)){
                    totalForecastEnergy += f.PvEstimate * 0.5;
                    var clipPeriod = f.PvEstimate-BasePlant.InverterCapacityAC;
                    if(clipPeriod > 0)
                        clippedEnergy += (double)clipPeriod * 0.5; 
                }
            }
            return (double)BasePlant.BatteryCapacity!-clippedEnergy;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred when trying to get the Solcast forecast for the next day");
            return -1;
        }
    }
    public abstract void SetNightChargeDischargeJobs();
    public abstract double GetCurrentSoc();
    public abstract void SetSettings();
    public abstract string GetInverterToken();
}
