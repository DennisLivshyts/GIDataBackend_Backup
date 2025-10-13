using System;

namespace GIDataBackend.DTOs
{
    public record UserDto(int Id, string Username, string? FirstName, string? LastName, string? Email, string? Title, string? Notes, bool IsAdmin, DateTimeOffset CreatedAt, string? CreatedBy);
}