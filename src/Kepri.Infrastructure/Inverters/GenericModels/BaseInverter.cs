using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Kepri.Domain.DBModels;
using Kepri.Domain.Entities;
using Kepri.Domain.Inverters;
using Kepri.Infrastructure.Caching;
using Kepri.Infrastructure.DB;
using Kepri.Infrastructure.Extensions;
using Kepri.Infrastructure.Inverters.Huawei;
using Kepri.Infrastructure.Solcast;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;

namespace Kepri.Infrastructure.Inverters.GenericModels;


public abstract class BaseInverter : IInverter
{
    public PvPlant BasePlant {get; set;}
    protected readonly HttpClient _httpClient;
    protected readonly ILogger _logger;
    protected readonly IRedisCacheService _cache;
    protected readonly IConfiguration _configuration;
    public BaseInverter(
        PvPlant plant,
        IRedisCacheService cache,
        ILogger logger,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory
    ){
        BasePlant = plant;
        _httpClient = httpClientFactory.CreateClient("InverterClient");
        _cache=cache;
        _logger=logger;
        _configuration = configuration;
    }

    protected BaseInverter()
    {
        
    }

    public abstract Task<RealtimeDatum> GetRealTimeData();

    /// <summary>
    /// does all the fancy calculations to get the charge and discharge tasks 
    /// with DateTimes too from the algorithm and
    /// </summary>
    /// <returns>generic timeslots for the charge and discharge jobs</returns>
    protected async Task<IEnumerable<GenericChargeOrDischargeTask>> GetNightlyTasks(){
        List<GenericChargeOrDischargeTask> tasks = new();


        /*  C = Current battery state of charge. (KWh)

            T = The target state of charge for the morning. (KWh)

            S_C = The normalized charge rate of the battery. If C is greater than half the capacity 
                it is set to the discharge rate to avoid capping out the battery. (KW)

            S_D = The normalized discharge rate of the battery. If C is greater than half the capacity 
                it is set to the discharge rate to avoid capping out the battery. (KW)

            N_P = The length of night rate. (hours)

            t_m = The maximum time the battery is able to spend discharging within night range while
                reachint the target percentage when night rate ends.

            [t_1...t_5] = the time segments either spent charging or discharging depending on the initial
                state of charge
        */
        double C = await GetCurrentSoc();
        double T = await GetTargetSOC();
        double batteryCapacity = (double)BasePlant.BatteryCapacity;
        double batteryChargeRate = (double)BasePlant.BatteryChargeRateAc!;
        double batteryDischargeRate = (double)BasePlant.BatteryDischargeRate;
        
        double S_C = C < batteryCapacity / 2 ? batteryChargeRate : batteryDischargeRate;
        double S_D = C < batteryCapacity / 2 ? batteryDischargeRate : batteryChargeRate;
        double N_P = (double)(BasePlant.NightRateEnd - BasePlant.NightRateStart).TotalHours;
        double t_m = (T - C - N_P*S_C) / (S_D - S_C);
        double t_2 = t_m / 2;
        double t_3 = -t_m * S_D / (2 * S_C);
        double t_4 = t_2;
        double t_5 = (N_P - t_4 - t_3 - t_2) * (-((C + T) * (C + T)) + 2 * batteryCapacity * (C + T)) / (2 * batteryCapacity * batteryCapacity);
        double t_1 = N_P - t_5 - t_4 - t_3 - t_2;

        DateTime now = DateTime.Now;

        DateTime startTime = DateTime.Today.Add(BasePlant.NightRateStart.ToTimeSpan());
        DateTime endTime = DateTime.Today.Add(BasePlant.NightRateEnd.ToTimeSpan());

        if (double.IsNaN(t_1) || double.IsNaN(t_3) || double.IsNaN(t_5))
            return tasks;
        
        // Determine the EJobType for each task
        bool isChargingFirst = C < batteryCapacity / 2;
        EJobType[] jobTypes = isChargingFirst
            ? [EJobType.CHARGE, EJobType.DISCHARGE, EJobType.CHARGE, EJobType.DISCHARGE, EJobType.CHARGE]
            : [EJobType.DISCHARGE, EJobType.CHARGE, EJobType.DISCHARGE, EJobType.CHARGE, EJobType.DISCHARGE];

        // Add tasks based on calculated times
        tasks.Add(new(startTime, startTime.AddHours(t_1), jobTypes[0]));
        tasks.Add(new(startTime.AddHours(t_1), startTime.AddHours(t_1 + t_2), jobTypes[1]));
        tasks.Add(new(startTime.AddHours(t_1 + t_2), startTime.AddHours(t_1 + t_2 + t_3), jobTypes[2]));
        tasks.Add(new(startTime.AddHours(t_1 + t_2 + t_3), startTime.AddHours(t_1 + t_2 + t_3 + t_4), jobTypes[3]));

        if (t_5 > 0)
        {
            tasks.Add(new(startTime.AddHours(t_1 + t_2 + t_3 + t_4), startTime.AddHours(t_1 + t_2 + t_3 + t_4 + t_5), jobTypes[4]));
        }

        return tasks;
    }

    protected async Task<(IEnumerable<GenericChargeOrDischargeTask>, double, double)> GetNightlyTasksNEW()
    {
        List<GenericChargeOrDischargeTask> tasks = new();
        double currentSOC = await GetCurrentSoc();
        double targetSOCForMorning = await GetTargetSOC();
        double batteryCapacity = (double)BasePlant.BatteryCapacity;

        bool chargeNow = currentSOC < batteryCapacity / 2;
        double normalizedChargeRate = chargeNow ? (double)BasePlant.BatteryChargeRateAc! : (double)BasePlant.BatteryDischargeRate;
        double normalizedDischargeRate = chargeNow ? (double)BasePlant.BatteryDischargeRate : (double)BasePlant.BatteryChargeRateAc!;

        double nightRateLength = (double)(BasePlant.NightRateEnd - BasePlant.NightRateStart).TotalHours;
        double maximumNightlyDischargeTime = (targetSOCForMorning - currentSOC - nightRateLength * normalizedChargeRate) / (normalizedDischargeRate - normalizedChargeRate);

        byte numberOfDichargeTimeSlots = 1;

        bool isValid = false;
        double dischargeTimeSlotLength = 0, rechargeTimeSlotLength = 0, lastTimeSlotLength = 0, firstTimeSlotLength = 0;
        while (!isValid)
        {
            dischargeTimeSlotLength = (double)maximumNightlyDischargeTime / numberOfDichargeTimeSlots;

            rechargeTimeSlotLength = numberOfDichargeTimeSlots == 1 ? 0 : (double)(-dischargeTimeSlotLength * normalizedDischargeRate) / normalizedChargeRate;

            lastTimeSlotLength = (nightRateLength - maximumNightlyDischargeTime - ((numberOfDichargeTimeSlots - 1) * rechargeTimeSlotLength))
                * (
                    -((currentSOC + targetSOCForMorning) * (currentSOC + targetSOCForMorning))
                    + 2 * batteryCapacity * (currentSOC + targetSOCForMorning))
                / (2 * batteryCapacity * batteryCapacity);

            firstTimeSlotLength = nightRateLength -
                maximumNightlyDischargeTime -
                ((numberOfDichargeTimeSlots - 1) * rechargeTimeSlotLength) -
                lastTimeSlotLength;

            double workingSOC = currentSOC + firstTimeSlotLength * normalizedChargeRate;
            chargeNow = !chargeNow;
            if (numberOfDichargeTimeSlots != 1)
                for (int i = 0; i < 2*numberOfDichargeTimeSlots - 1; i++)
                {
                    if (workingSOC > batteryCapacity || workingSOC < 0)
                        goto TryAgain;

                    if (chargeNow)
                        workingSOC += rechargeTimeSlotLength * normalizedChargeRate;
                    else
                        workingSOC += dischargeTimeSlotLength * normalizedDischargeRate;

                    chargeNow = !chargeNow;
                }
            else
            {
                if (workingSOC > batteryCapacity || workingSOC < 0)
                    goto TryAgain;
                workingSOC += dischargeTimeSlotLength * normalizedDischargeRate;
                if (workingSOC > batteryCapacity || workingSOC < 0)
                    goto TryAgain;
            }


            break;

        TryAgain:
            chargeNow = currentSOC < batteryCapacity / 2;

            numberOfDichargeTimeSlots++;
        }

        // reset charge now because it could be fucked up from the timeslot adjustment loop
        chargeNow = currentSOC < batteryCapacity / 2;
        DateTime lastend = DateTime.Today.Add(BasePlant.NightRateStart.AddHours(firstTimeSlotLength).ToTimeSpan());
        // Add the first timeslot
        tasks.Add(
            new(
                DateTime.Today.Add(BasePlant.NightRateStart.ToTimeSpan()),
                lastend,
                chargeNow ? EJobType.CHARGE : EJobType.DISCHARGE
            )
        );
        chargeNow = !chargeNow;
        if (numberOfDichargeTimeSlots == 1)
        {
            tasks.Add(
                new(
                    lastend,
                    lastend.AddHours(maximumNightlyDischargeTime),
                    chargeNow ? EJobType.CHARGE : EJobType.DISCHARGE
                )
            );
            chargeNow = !chargeNow;
        }
        else
        {
            for (int i = 0; i < 2 * numberOfDichargeTimeSlots - 1; i++)
            {
                if (chargeNow)
                {
                    tasks.Add(
                        new(
                            lastend,
                            lastend.AddHours(rechargeTimeSlotLength),
                            EJobType.CHARGE
                        )
                    );
                    lastend = lastend.AddHours(rechargeTimeSlotLength);
                }
                else
                {
                    tasks.Add(
                        new(
                            lastend,
                            lastend.AddHours(dischargeTimeSlotLength),
                            EJobType.DISCHARGE
                        )
                    );
                    lastend = lastend.AddHours(dischargeTimeSlotLength);
                }
                chargeNow = !chargeNow;
            }
        }
        // Add the last timeslot
        tasks.Add(
            new(
                DateTime.Today.Add(BasePlant.NightRateEnd.ToTimeSpan()).AddHours(-lastTimeSlotLength),
                DateTime.Today.Add(BasePlant.NightRateEnd.ToTimeSpan()),
                chargeNow ? EJobType.CHARGE : EJobType.DISCHARGE
            )
        );

        return (tasks, currentSOC, targetSOCForMorning);
    }

    /// <summary>
    /// Gets the target SOC by getting the amount of clipping forecast for the next day 
    /// and then taking it from the battery capacity.
    /// </summary>
    /// <returns>the Target SOC for the end of night rate in kWh.</returns>
    public virtual async Task<double> GetTargetSOC(){
        try
        {

            double totalForecastEnergy = 0;
            var response = await _httpClient.GetAsync(
                $"https://api.solcast.com.au/rooftop_sites/{BasePlant.SolcastResourceId}/forecasts?format=json&api_key={BasePlant.SolcastApiKey.DecryptSecret()}"
            );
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
                    var clipPeriod = f.PvEstimate-BasePlant.InverterCapacityAc;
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
    public abstract Task<double> GetCurrentSoc();
    public abstract void SetSettings();
}
