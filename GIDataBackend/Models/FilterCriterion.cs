using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace GIDataBackend.Models
{
    [Table("FilterCriteria")]
    public class FilterCriterion
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int FilterGroupId { get; set; }

    [ForeignKey("FilterGroupId")]
    [JsonIgnore]
    public FilterGroup? FilterGroup { get; set; }

        // Column name in GIDataReport to filter against, e.g. 'Facility', 'Department'
        [Required]
        [StringLength(100)]
        public string Column { get; set; } = null!;

        // Operator: Equals, In, Contains, GreaterThan, LessThan, DateRange
        [Required]
        [StringLength(50)]
        public string Operator { get; set; } = "Equals";

        // Value or comma-separated values for 'In'
        [Required]
        public string Value { get; set; } = null!;
    }
}
