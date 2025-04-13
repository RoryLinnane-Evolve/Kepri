using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Kepri.Domain.Entities;

[Table("installs")]
public class Install : BaseModel
{
    [PrimaryKey("id")]
    public string Id { get; set; } = default!;
    [Column("installer_id")]
    public string InstallerId { get; set; } = default!;
    [Column("customer_id")]
    public string CustomerId { get; set; } = default!;
    [Column("created_at")]
    public DateTime? CreatedAt { get; set; }
    [Column("licensed")]
    public bool Licensed { get; set; }
    [Column("expiry_date")]
    public DateTime? ExpiryDate { get; set; }

}