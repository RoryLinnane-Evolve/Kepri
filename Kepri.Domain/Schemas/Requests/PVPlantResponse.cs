using System;
using Kepri.Domain.DBModels;
using Kepri.Infrastructure.DB;

namespace Kepri.Domain.Schemas.Requests;

public class PVPlantResponse : PvPlant
{
    public CreateHuaweiDetails? HuaweiDetails { get; set; }
    public CreateHuaweiDetails? SolisDetails { get; set; }
}
