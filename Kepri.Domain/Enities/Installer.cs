using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Kepri.Domain.Entities;

[Table("installers")]
public class Installer : BaseModel
{
    [PrimaryKey("id")]
    [Column("id")]
    public string Id { get; set; }= default!;
    [Column("company_name")]
    public string CompanyName { get; set; }= default!;
    [Column("representative_name")]
    public string RepresentativeName { get; set; }= default!;
    [Column("created_at")]
    public DateTime CreatedAt { get; set; }
    [Column("registration_id")]
    public string RegistrationId { get; set; }= default!;

}
