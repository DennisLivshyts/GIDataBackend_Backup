using System.ComponentModel.DataAnnotations;

namespace GIDataBackend.DTOs
{
    public class UserCreateDto
    {
        [Required]
        public string Username { get; set; } = null!;
        public string? Email { get; set; }
        public string? Title { get; set; }
        public string? Notes { get; set; }
        public bool IsAdmin { get; set; } = false;
    }
}