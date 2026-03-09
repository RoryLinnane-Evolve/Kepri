using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Kepri.Domain.Schemas.Requests;

namespace Kepri.Domain.DBModels;

[Table("solis_details", Schema = "kepri")]
public partial class SolisDetail : CreateSolisDetails
{
    [Key]
    [Column("id")]
    public Guid Id { get; set; }

    [Column("solis_api_key")]
    public new string SolisApiKey { get; set; } = null!;

    [Column("solis_api_secret")]
    public new string SolisApiSecret { get; set; } = null!;

    [Column("station_id")]
    public string StationId { get; set; } = null!;

    [Column("inverter_sn")]
    public string InverterSerialNumber { get; set; } = null!;
}
