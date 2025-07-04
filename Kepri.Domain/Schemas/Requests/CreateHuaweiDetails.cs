using System;

namespace Kepri.Domain.Schemas.Requests;

public class CreateHuaweiDetails
{
    /// <summary>Encrypted</summary>
    public string UserName { get; set; } = null!;
    /// <summary>Encrypted</summary>
    public string SystemCode { get; set; } = null!;
    public string PlantCodes { get; set; } = null!;
    /// <summary>Encrypted</summary>
    public string  IpAddress { get; set; } = null!;
    public string BatteryDeviceNumber { get; set; } = null!;
    public bool IsNull()
    {
        return string.IsNullOrEmpty(UserName) || 
            string.IsNullOrEmpty(SystemCode) || 
            string.IsNullOrEmpty(PlantCodes) || 
            string.IsNullOrEmpty(IpAddress);
    }
}
