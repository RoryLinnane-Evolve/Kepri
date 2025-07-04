using System;
using System.Collections.Generic;
using Kepri.Domain.Schemas.Requests;

namespace Kepri.Domain.DBModels;


public partial class HuaweiDetail : CreateHuaweiDetails
{
    public Guid Id { get; set; }
}
