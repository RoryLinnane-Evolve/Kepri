using System;
using System.Collections.Generic;

namespace KepriAPI.Models.DB;

public partial class PvPlant
{
    public Guid Id { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public string? IpAddress { get; set; }

    public string? SolcastApiKey { get; set; }

    public string? PlantCodes { get; set; }

    public Guid? InstallId { get; set; }

    public string? Name { get; set; }

    public int? Azimuth { get; set; }

    public int? Tilt { get; set; }

    public double? InverterCapacityAc { get; set; }

    public double? PanelsCapacityDc { get; set; }

    public double? BatteryCapacity { get; set; }

    public double? BatteryChargeSpeed { get; set; }

    public double? BatteryDischargeSpeed { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? SolcastResourceId { get; set; }

    public string? Address { get; set; }

    public virtual Install? Install { get; set; }

    public virtual ICollection<RealtimeDatum> RealtimeData { get; set; } = new List<RealtimeDatum>();
}
