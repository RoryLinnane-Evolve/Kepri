using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace KepriAPI.Models.Tables
{
    [Table("installers")]
    public class Installer : BaseModel
    {
        [PrimaryKey("id")]
        [Column("id")]
        public string Id { get; set; }
        [Column("company_name")]
        public string CompanyName { get; set; }
        [Column("representative_name")]
        public string RepresentativeName { get; set; }
        [Column("created_at")]
        public DateTime CreatedAt { get; set; }
        [Column("registration_id")]
        public string RegistrationId { get; set; }

    }
}