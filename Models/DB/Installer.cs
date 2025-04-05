using System;
using System.Collections.Generic;

namespace KepriAPI.Models.DB;

public partial class Installer
{
    public Guid Id { get; set; }

    public string? CompanyName { get; set; }

    public string? RepresentativeName { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? RegistrationId { get; set; }

    public virtual ICollection<Install> Installs { get; set; } = new List<Install>();

    public virtual ICollection<License> Licenses { get; set; } = new List<License>();
}
