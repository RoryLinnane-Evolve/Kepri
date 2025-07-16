using System;
using System.Runtime.ConstrainedExecution;
using Kepri.Domain.Schemas.Requests;

namespace Kepri.Domain.RLModels;

public sealed class RLModelInput
{
    public float InverterCapacityAc { get; set; }
    public float PanelsCapacityDc { get; set; }
    public float BatteryCapacity { get; set; }
    public float BatteryChargeRateAc { get; set; }
    public float BatteryChargeRateDc { get; set; }
    public float BatteryDischargeRate { get; set; }
    public ElectricityRateTimeslot[] ElectricityPrices { get; set; }
    public SolarForecastTimeslot[] SolarForecast { get; set; }

    public RLModelInput(ElectricityRateTimeslot[] electricityPrices, SolarForecastTimeslot[] solarForecast)
    {
        ElectricityPrices = electricityPrices;
        SolarForecast = solarForecast;
    }
}

public sealed class ElectricityRateTimeslot
{
    public decimal PricePerKwh { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public sealed class SolarForecastTimeslot
{
    public double Generation { get; set; }
    public TimeOnly StartTime { get; set; } 
    public TimeOnly EndTime { get; set; }
}
