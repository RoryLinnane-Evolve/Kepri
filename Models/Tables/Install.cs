using System.ComponentModel.DataAnnotations.Schema;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace KepriAPI.Models.Tables
{
    [Table("installs")]
    public class Install : BaseModel
    {
        [PrimaryKey("id")]
        public string Id { get; set; }
        [Column("installer_id")]
        public string InstallerId { get; set; }
        [Column("customer_id")]
        public string CustomerId { get; set; }
        [Column("created_at")]
        public DateTime? CreatedAt { get; set; }
        [Column("licensed")]
        public bool Licensed { get; set; }
        [Column("expiry_date")]
        public DateTime? ExpiryDate { get; set; }

    }

    public  class InstallResponse
    {
        public string Id { get; set; }
        public string InstallerId { get; set; }
        public string CustomerId { get; set; }
        public DateTime? CreatedAt { get; set; }
        public bool Licensed { get; set; }
        public DateTime? ExpiryDate { get; set; }

    }


    public class CreateInstallRequest
    {
        public string InstallerId { get; set; }
        public string CustomerId { get; set; }
    }
}