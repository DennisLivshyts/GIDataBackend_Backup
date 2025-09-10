using GIDataBackend.DTOs;

public interface IAuthService
{
    Task<(bool Success, UserDto? User, string? ErrorMessage)> AuthenticateAsync(string username, string password);
    string GenerateJwtToken(UserDto user);
}