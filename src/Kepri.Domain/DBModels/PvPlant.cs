using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Kepri.Domain.Schemas.Requests;

namespace Kepri.Domain.DBModels;

[Table("pv_plants", Schema = "kepri")]
public partial class PvPlant : BasePlant
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; }

    [Column("name")]
    public new string Name { get; set; } = null!;

    [Column("latitude")]
    public new double Latitude { get; set; }

    [Column("longitude")]
    public new double Longitude { get; set; }

    [Column("azimuth")]
    public new float Azimuth { get; set; }

    [Column("battery_capacity")]
    public new float BatteryCapacity { get; set; }

    [Column("battery_charge_rateAC")]
    public new float BatteryChargeRateAc { get; set; }

    [Column("battery_charge_rateDC")]
    public new float BatteryChargeRateDc { get; set; }

    [Column("battery_discharge_rate")]
    public new float BatteryDischargeRate { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("customer_id")]
    public new Guid CustomerId { get; set; }

    [Column("installer_id")]
    public new Guid InstallerId { get; set; }

    [Column("inverter_capacityAC")]
    public new float InverterCapacityAc { get; set; }

    [Column("inverter_type_id")]
    public new long InverterTypeId { get; set; }

    [Column("location_description")]
    public string? LocationDescription { get; set; }

    [Column("panels_capacityDC")]
    public new float PanelsCapacityDc { get; set; }

    [Column("solcast_api_key")]
    public new string? SolcastApiKey { get; set; }

    [Column("solcast_resource_id")]
    public new string? SolcastResourceId { get; set; }

    [Column("tilt")]
    public new float Tilt { get; set; }

    [Column("night_rate_start")]
    public new TimeOnly NightRateStart { get; set; }

    [Column("night_rate_end")]
    public new TimeOnly NightRateEnd { get; set; }

    public static explicit operator PvPlant(CreatePVPlantRequest request)
    {
        return new PvPlant
        {
            Name = request.Name,
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Azimuth = request.Azimuth,
            Tilt = request.Tilt,
            InverterCapacityAc = request.InverterCapacityAc,
            PanelsCapacityDc = request.PanelsCapacityDc,
            BatteryCapacity = request.BatteryCapacity,
            BatteryChargeRateAc = request.BatteryChargeRateAc,
            BatteryChargeRateDc = request.BatteryChargeRateDc,
            BatteryDischargeRate = request.BatteryDischargeRate,
            InverterTypeId = request.InverterTypeId,
            CustomerId = request.CustomerId,
            InstallerId = request.InstallerId,
            SolcastApiKey = string.Empty,
            SolcastResourceId = request.SolcastResourceId,
            LocationDescription = string.Empty,
            NightRateStart = request.NightRateStart,
            NightRateEnd = request.NightRateEnd
        };
    }
}
