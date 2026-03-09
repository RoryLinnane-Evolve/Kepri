using System;
using System.Runtime.ConstrainedExecution;

namespace Kepri.ML.RLModels;

public sealed class RLModelInput(
    ElectricityRateTimeslot[] electricityPrices, 
    SolarForecastTimeslot[] solarForecast, 
    AverageHouseUsageTimeslot[] averageHouseUsage
)
{
    public InverterProperties InverterProperties { get; set; } = new InverterProperties();
    public ElectricityRateTimeslot[] ElectricityPrices { get; set; } = electricityPrices;
    public SolarForecastTimeslot[] SolarForecast { get; set; } = solarForecast;
    public AverageHouseUsageTimeslot[] AverageHouseUsage { get; set; } = averageHouseUsage;
}

public sealed class InverterProperties {
    public float InverterCapacityAc { get; set; }
    public float PanelsCapacityDc { get; set; }
    public float BatteryCapacity { get; set; }
    public float BatteryChargeRateAc { get; set; }
    public float BatteryChargeRateDc { get; set; }
    public float BatteryDischargeRate { get; set; }
}
public enum InverterState {
    DISPATCH_CHARGE,
    DISPATCH_DISCHARGE,
    MAX_SELF_CONSUMPTION,
    IDLE,
    TOU_FED_TO_GRID_PREFERENCE,
    TOU_CHARGE_PREFERENCE
}

public sealed class InverterAction {
    public InverterState BatteryState { get; set; }
    public float Minutes { get; set; }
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
    public int Minutes { get; set; }
}

public sealed class AverageHouseUsageTimeslot
{
    public double HouseLoad { get; set; }
    public int Minutes { get; set; }
}
