using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace KepriAPI.Models.Tables.PVPlant;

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

    public bool IsNull(){
        if (string.IsNullOrWhiteSpace(Id) ||
        string.IsNullOrWhiteSpace(IpAddress) ||
        string.IsNullOrWhiteSpace(SolcastApiKey) ||
        string.IsNullOrWhiteSpace(SolcastResourceId) ||
        string.IsNullOrWhiteSpace(PlantCodes) ||
        string.IsNullOrWhiteSpace(InstallId) ||
        string.IsNullOrWhiteSpace(Name) ||
        Latitude == null ||
        Longitude == null ||
        Azimuth == null ||
        Tilt == null ||
        InverterCapacityAC == null ||
        PanelsCapacityDC == null ||
        BatteryCapacity == null ||
        BatteryChargeRate == null ||
        BatteryDischargeRate == null)
    {
        return true;  // At least one property is null
    }
    
    return false;  // No null properties found
    }
}