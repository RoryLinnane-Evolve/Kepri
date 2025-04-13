namespace Kepri.API.Models.Tables.PVPlant;

public class PVPlantResponse
{
    public string Id { get; set; } = default!;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string IpAddress { get; set; } = default!;
    public string SolcastApiKey { get; set; } = default!;
    public DateTime CreatedAt { get; set; }
    public string SolcastResourceId { get; set; } = default!;
    public string PlantCodes { get; set; } = default!;
    public string InstallId { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Address { get; set; } = default!;
    public int? Azimuth { get; set; }
    public int? Tilt { get; set; }
    public double? InverterCapacityAC { get; set; }
    public double? PanelsCapacityDC { get; set; }
    public double? BatteryCapacity { get; set; }
    public double? BatteryChargeSpeed { get; set; }
    public double? BatteryDischargeSpeed { get; set; }
}