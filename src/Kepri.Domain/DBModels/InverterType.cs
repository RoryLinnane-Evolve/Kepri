using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Kepri.Domain.DBModels;

[Table("inverter_types", Schema = "kepri")]
[Index(nameof(Name), IsUnique = true)]
public partial class InverterType
{
    [Key]
    [Column("id")]
    public long Id { get; set; }

    [Required]
    [Column("name")]
    public string Name { get; set; } = null!;

    public virtual ICollection<PvPlant> PvPlants { get; set; } = new List<PvPlant>();
}
