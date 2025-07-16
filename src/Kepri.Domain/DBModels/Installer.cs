using System;
using System.Collections.Generic;

namespace Kepri.Domain.DBModels;


public partial class Installer
{
    public Guid Id { get; set; }

    public string? CompanyName { get; set; }

    public string? RepresentativeName { get; set; }

    public DateTime CreatedAt { get; set; }

    public string? RegistrationId { get; set; }
}
