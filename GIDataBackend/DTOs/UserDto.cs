using System;

namespace GIDataBackend.DTOs
{
    public record UserDto(int Id, string Username, string? Email, string? Title, string? Notes, bool IsAdmin, DateTimeOffset CreatedAt, string? CreatedBy);
}