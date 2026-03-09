using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kepri.Domain.DBModels;

[Table("installers", Schema = "kepri")]
[Index(nameof(RegistrationId), IsUnique = true)]
public partial class Installer
{
    [Key]
    [Column("id")]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public Guid Id { get; set; }

    [Column("company_name")]
    public string? CompanyName { get; set; }

    [Column("representative_name")]
    public string? RepresentativeName { get; set; }

    [Column("created_at")]
    public DateTime CreatedAt { get; set; }

    [Column("registration_id")]
    public string? RegistrationId { get; set; }
}
