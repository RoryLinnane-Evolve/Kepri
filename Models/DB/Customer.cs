using System;
using System.Collections.Generic;

namespace KepriAPI.Models.DB;

public partial class Customer
{
    public Guid Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? Name { get; set; }

    public virtual ICollection<Install> Installs { get; set; } = new List<Install>();

    public virtual ICollection<License> Licenses { get; set; } = new List<License>();
}
