using System;
using System.Collections.Generic;

namespace Kepri.Domain.DBModels;

public partial class InverterType
{
    public long Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<PvPlant> PvPlants { get; set; } = new List<PvPlant>();
}
