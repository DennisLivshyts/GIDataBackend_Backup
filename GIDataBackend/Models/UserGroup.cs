using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace GIDataBackend.Models
{
    [Table("UserGroups")]
    public class UserGroup
    {
        [Key]
        public int Id { get; set; }

        public int UserId { get; set; }
    [ForeignKey("UserId")]
    [JsonIgnore]
    public User? User { get; set; }

        public int FilterGroupId { get; set; }
    [ForeignKey("FilterGroupId")]
    [JsonIgnore]
    public FilterGroup? FilterGroup { get; set; }
    }
}
