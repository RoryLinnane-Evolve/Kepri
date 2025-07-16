using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Kepri.Domain.Entities;
[Table("realtime_data")]
public class RealTimeData : BaseModel
{
    
    [PrimaryKey("id",false)]
    public string Id { get; set; }= default!;
    [Column("plant_id")]
    public string PlantId { get; set; }= default!;
    [Column("timestamp")]
    public DateTime TimeStamp { get; set; }
    [Column("battery_dod")]
    public double BatteryDOD { get; set; }
    [Column("battery_soc")]
    public double BatterySOC { get; set; }
    [Column("load_power")]
    public double LoadPower { get; set; }
    [Column("meter_power")]
    public double MeterPower { get; set; }
    [Column("battery_power")]
    public double BatteryPower { get; set; }
    [Column("pv_power")]
    public double PVPower { get; set; }
    [Column("day_income")]
    public double DayIncome { get; set; }
}
