using System;
using System.Collections.Generic;

namespace KepriAPI.Models.DB;

public partial class RealtimeDatum
{
    public Guid Id { get; set; }

    public Guid? PlantId { get; set; }

    public DateTime Timestamp { get; set; }

    public double? BatteryDod { get; set; }

    public double? BatterySoc { get; set; }

    public double? LoadPower { get; set; }

    public double? MeterPower { get; set; }

    public double? BatteryPower { get; set; }

    public double? PvPower { get; set; }

    public double? DayIncome { get; set; }

    public virtual PvPlant? Plant { get; set; }
}
