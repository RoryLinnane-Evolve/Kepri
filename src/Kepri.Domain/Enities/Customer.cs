using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Kepri.Domain.Entities
{
    [Table("customers")]
    public class Customer : BaseModel
    {
        [PrimaryKey("id")]
        [Column("id")]
        public string Id { get; set; } = default!;
        [Column("name")]
        public string Name { get; set; }= default!;
        [Column("created_at")]
        public DateTime CreatedAt { get; set; }

    }
}