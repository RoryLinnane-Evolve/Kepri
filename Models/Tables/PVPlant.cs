using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace KepriAPI.Models.Tables;

[Table("pv_plants")]
public class PVPlant : BaseModel
{
    [PrimaryKey("id", false)]
    public int Id { get; set; }
    [Column("user_id")]
    public string UserId { get; set; }
    [Column("latitude")]
    public decimal? Latitude { get; set; }
    [Column("longitude")]
    public decimal? Longitude { get; set; }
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
}

public class CreatePVPlantRequest{
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string IpAddress { get; set; }
    public string SolcastApiKey { get; set; }
    public string SolcastResourceId { get; set; }
    public string PlantCodes { get; set; }
}

public class PVPlantResponse{
    public int Id { get; set; }
    public string UserId { get; set; }
    public decimal? Latitude { get; set; }
    public decimal? Longitude { get; set; }
    public string IpAddress { get; set; }
    public string SolcastApiKey { get; set; }
    public DateTime CreatedAt { get; set; }
    public string SolcastResourceId { get; set; }
    public string PlantCodes { get; set; }
}