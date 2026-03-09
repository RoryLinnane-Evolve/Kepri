using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Kepri.Domain.Schemas.Requests;

namespace Kepri.Domain.DBModels;

[Table("huawei_details", Schema = "kepri")]
public partial class HuaweiDetail : CreateHuaweiDetails
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; }

    [Column("ip_address")]
    public new string IpAddress { get; set; } = null!;

    [Column("plant_codes")]
    public new string PlantCodes { get; set; } = null!;

    [Column("system_code")]
    public new string SystemCode { get; set; } = null!;

    [Column("user_name")]
    public new string UserName { get; set; } = null!;

    [Column("battery_device_number")]
    public new string BatteryDeviceNumber { get; set; } = null!;
}
