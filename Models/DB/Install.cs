using System;
using System.Collections.Generic;

namespace KepriAPI.Models.DB;

public partial class Install
{
    public Guid Id { get; set; }

    public Guid? InstallerId { get; set; }

    public Guid? CustomerId { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Is the persons license active
    /// </summary>
    public bool Licensed { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual Installer? Installer { get; set; }

    public virtual ICollection<License> Licenses { get; set; } = new List<License>();

    public virtual ICollection<PvPlant> PvPlants { get; set; } = new List<PvPlant>();
}
