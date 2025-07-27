using System;
using System.Runtime.ConstrainedExecution;

namespace Kepri.ML.RLModels;

public sealed class RLModelInput(ElectricityRateTimeslot[] electricityPrices, SolarForecastTimeslot[] solarForecast, AverageHouseUsageTimeslot[] averageHouseUsage)
{
    public float InverterCapacityAc { get; set; }
    public float PanelsCapacityDc { get; set; }
    public float BatteryCapacity { get; set; }
    public float BatteryChargeRateAc { get; set; }
    public float BatteryChargeRateDc { get; set; }
    public float BatteryDischargeRate { get; set; }
    public ElectricityRateTimeslot[] ElectricityPrices { get; set; } = electricityPrices;
    public SolarForecastTimeslot[] SolarForecast { get; set; } = solarForecast;
    public AverageHouseUsageTimeslot[] AverageHouseUsage { get; set; } = averageHouseUsage;
}

public sealed class ElectricityRateTimeslot
{
    public decimal PricePerKwh { get; set; }
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }

    public override string ToString()
    {
        return $"{StartTime} - {EndTime}: €{PricePerKwh:C}";
    }
}

public sealed class SolarForecastTimeslot
{
    public double Generation { get; set; }
    public TimeOnly StartTime { get; set; } 
    public TimeOnly EndTime { get; set; }
}

public sealed class AverageHouseUsageTimeslot
{
    public double HouseLoad { get; set; }
    public TimeOnly StartTime { get; set; } 
    public TimeOnly EndTime { get; set; }
}
