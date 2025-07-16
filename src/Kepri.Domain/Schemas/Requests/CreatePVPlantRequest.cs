using Kepri.Domain.DBModels;
using Kepri.Infrastructure.DB;

namespace Kepri.Domain.Schemas.Requests;

public class BasePlant
{
    public string Name { get; set; } = null!;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public float Azimuth { get; set; }
    public float Tilt { get; set; }
    public float InverterCapacityAc { get; set; }
    public float PanelsCapacityDc { get; set; }
    public float BatteryCapacity { get; set; }
    public float BatteryChargeRateAc { get; set; }
    public float BatteryChargeRateDc { get; set; }
    public float BatteryDischargeRate { get; set; }
    public long InverterTypeId { get; set; }
    public Guid CustomerId { get; set; }
    public Guid InstallerId { get; set; }
    public string? SolcastApiKey { get; set; }
    public string? SolcastResourceId { get; set; }
    public TimeOnly NightRateStart { get; set; }
    public TimeOnly NightRateEnd { get; set; }

    public virtual bool IsNull()
    {
        // Use reflection to check all properties for null or default values
        foreach (var property in GetType().GetProperties())
        {
            var value = property.GetValue(this);
            if (value == null || value.Equals(GetDefaultValue(property.PropertyType)))
            {
                //return true;
            }
        }
        return false;
    }

    private static object? GetDefaultValue(Type type)
    {
        return type.IsValueType ? Activator.CreateInstance(type) : null;
    }
}
public class CreatePVPlantRequest : BasePlant
{
    public CreateHuaweiDetails? HuaweiDetails { get; set; }
    public CreateSolisDetails? SolisDetails { get; set; }

    public override bool IsNull()
    {
        // Check base properties
        if (base.IsNull())
            return true;

        // Validate that either HuaweiDetails or SolisDetails is provided
        if (HuaweiDetails == null && SolisDetails == null)
            return true;

        // Validate HuaweiDetails if provided
        if (HuaweiDetails != null && HuaweiDetails.IsNull())
            return true;

        // Validate SolisDetails if provided
        if (SolisDetails != null && SolisDetails.IsNull())
            return true;

        return false;
    }
}

public class UpdatePVPlantRequest : PvPlant
{    public CreateHuaweiDetails? HuaweiDetails { get; set; }
    public CreateSolisDetails? SolisDetails { get; set; }

    public override bool IsNull()
    {
        // Check base properties
        if (base.IsNull())
            return true;

        // Check additional properties
        if (Id == Guid.Empty || string.IsNullOrEmpty(LocationDescription))
            return true;

        // Validate that either HuaweiDetails or SolisDetails is provided
        if (HuaweiDetails == null && SolisDetails == null)
            return true;

        // Validate HuaweiDetails if provided
        if (HuaweiDetails != null && HuaweiDetails.IsNull())
            return true;

        // Validate SolisDetails if provided
        if (SolisDetails != null && SolisDetails.IsNull())
            return true;

        return false;
    }
}