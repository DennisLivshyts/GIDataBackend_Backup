using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GIDataBackend.Models
{
    [Table("FilterGroups")]
    public class FilterGroup
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Name { get; set; } = null!;

        [StringLength(500)]
        public string? Description { get; set; }

        // If true, group filters cannot be changed by regular users
        public bool IsLocked { get; set; } = false;

    // GroupType determines which physical table should be used for users in this group
    // Defaults to All
    public GroupType GroupType { get; set; } = GroupType.All;

    // Navigation - criteria table removed; groups are now static predefined types
    public ICollection<UserGroup>? UserGroups { get; set; }
    }
}
