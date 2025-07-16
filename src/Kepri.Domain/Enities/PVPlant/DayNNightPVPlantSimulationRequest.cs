namespace Kepri.API.Models.Tables.PVPlant;
public class DayNNightPVPlantSimulationRequest
{
    public double InverterCapacityAC { get; set; }
    public double BatteryCapacity { get; set; }
    public double Efficiency { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double DayRatePrice { get; set; }
    public double SellRatePrice { get; set; }
    public double NightRatePrice { get; set; }
}