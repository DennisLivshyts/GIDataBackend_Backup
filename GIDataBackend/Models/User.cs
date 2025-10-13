using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GIDataBackend.Models
{
    [Table("Users")]
    public class User
    {
        [Key]
        public int Id { get; set; }

        [Required, MaxLength(256)]
            public string Username { get; set; } = null!;

            [MaxLength(128)]
            public string? FirstName { get; set; }

            [MaxLength(128)]
            public string? LastName { get; set; }

        [MaxLength(256)]
        public string? Email { get; set; }

        [MaxLength(128)]
        public string? Title { get; set; }

        public string? Notes { get; set; }

        public bool IsAdmin { get; set; }

        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

        [MaxLength(256)]
        public string? CreatedBy { get; set; }
    }
}