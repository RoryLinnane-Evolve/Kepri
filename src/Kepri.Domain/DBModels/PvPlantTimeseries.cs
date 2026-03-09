using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Kepri.Domain.DBModels;

[Table("pv_plant_timeseries", Schema = "kepri")]
public partial class PvPlantTimeseries
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; }

    [Column("plant_id")]
    public Guid? PlantId { get; set; }

    [Column("timestamp")]
    public DateTime Timestamp { get; set; }

    [Column("battery_dod")]
    public double? BatteryDod { get; set; }

    [Column("battery_soc")]
    public double? BatterySoc { get; set; }

    [Column("load_power")]
    public double? LoadPower { get; set; }

    [Column("meter_power")]
    public double? MeterPower { get; set; }

    [Column("battery_power")]
    public double? BatteryPower { get; set; }

    [Column("pv_power")]
    public double? PvPower { get; set; }

    [Column("day_income")]
    public double? DayIncome { get; set; }
}
