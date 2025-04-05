using System;
using System.Collections.Generic;

namespace KepriAPI.Models.DB;

/// <summary>
/// Stores all the various licenes
/// </summary>
public partial class License
{
    public Guid Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public Guid? InstallerId { get; set; }

    public Guid? CustomerId { get; set; }

    public Guid? InstallId { get; set; }

    public long? LicenseType { get; set; }

    public double? LicenseCost { get; set; }

    public bool? IsActive { get; set; }

    public virtual Customer? Customer { get; set; }

    public virtual Install? Install { get; set; }

    public virtual Installer? Installer { get; set; }
}
