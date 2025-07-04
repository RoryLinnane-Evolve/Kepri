using System;
using System.Collections.Generic;
using Kepri.Domain.Schemas.Requests;

namespace Kepri.Domain.DBModels;

public partial class PvPlant : BasePlant
{
    public Guid Id { get; set; }
    public string? LocationDescription { get; set; }
    public DateTime CreatedAt { get; set; }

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
