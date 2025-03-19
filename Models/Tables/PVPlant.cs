using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace KepriAPI.Models.Tables;

[Table("pv_plants")]
public class PVPlant : BaseModel
{
    [PrimaryKey("id", false)]
    public string Id { get; set; }

    [Column("latitude")]
    public double? Latitude { get; set; }

    [Column("longitude")]
    public double? Longitude { get; set; }

    [Column("ip_address")]
    public string IpAddress { get; set; }

    [Column("solcast_api_key")]
    public string SolcastApiKey { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("solcast_resource_id")]
    public string SolcastResourceId { get; set; }

    [Column("plant_codes")]
    public string PlantCodes { get; set; }

    [Column("install_id")]
    public string InstallId { get; set; }

    [Column("name")]
    public string Name { get; set; }
    [Column("address")]
    public string Address { get; set; }

    [Column("azimuth")]
    public int? Azimuth { get; set; }

    [Column("tilt")]
    public int? Tilt { get; set; }

    [Column("inverter_capacity_AC")]
    public double? InverterCapacityAC { get; set; }

    [Column("panels_capacity_DC")]
    public double? PanelsCapacityDC { get; set; }

    [Column("battery_capacity")]
    public double? BatteryCapacity { get; set; }

    [Column("battery_charge_speed")]
    public double? BatteryChargeRate { get; set; }

    [Column("battery_discharge_speed")]
    public double? BatteryDischargeRate { get; set; }
}

public class CreatePVPlantRequest
{
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string IpAddress { get; set; }
    public string SolcastApiKey { get; set; }
    public string SolcastResourceId { get; set; }
    public string PlantCodes { get; set; }
    public string InstallId { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public int? Azimuth { get; set; }
    public int? Tilt { get; set; }
    public double? InverterCapacityAC { get; set; }
    public double? PanelsCapacityDC { get; set; }
    public double? BatteryCapacity { get; set; }
    public double? BatteryChargeSpeed { get; set; }
    public double? BatteryDischargeSpeed { get; set; }
}

public class PVPlantResponse : PVPlant
{
    public string Id { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string IpAddress { get; set; }
    public string SolcastApiKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public string SolcastResourceId { get; set; }
    public string PlantCodes { get; set; }
    public string InstallId { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public int? Azimuth { get; set; }
    public int? Tilt { get; set; }
    public double? InverterCapacityAC { get; set; }
    public double? PanelsCapacityDC { get; set; }
    public double? BatteryCapacity { get; set; }
    public double? BatteryChargeSpeed { get; set; }
    public double? BatteryDischargeSpeed { get; set; }
}

public class PVPlantAnalyticsRequest
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string IpAddress { get; set; }
    public string PlantCodes { get; set; }
}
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