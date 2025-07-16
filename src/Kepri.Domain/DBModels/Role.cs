using System;
using System.Collections.Generic;

namespace Kepri.Domain.DBModels;


public partial class Role
{
    public long Id { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }
}
