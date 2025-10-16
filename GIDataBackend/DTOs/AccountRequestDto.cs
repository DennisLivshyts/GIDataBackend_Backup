using System;

namespace GIDataBackend.DTOs
{
    public class AccountRequestDto
    {
        public string NetworkLogin { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string Group { get; set; } = "GI";
        public string Role { get; set; } = "user";
        public string? ManagerName { get; set; }
        public string? ManagerEmail { get; set; }
    }
}
