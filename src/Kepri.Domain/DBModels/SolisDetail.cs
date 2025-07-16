using System;
using System.Collections.Generic;
using Kepri.Domain.Schemas.Requests;

namespace Kepri.Domain.DBModels;


public partial class SolisDetail : CreateSolisDetails
{
    public Guid Id { get; set; }
    public string StationId { get; set; } = null!;
    public string InverterSerialNumber { get; set; } = null!;
}
