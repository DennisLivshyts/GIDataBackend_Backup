using System.DirectoryServices.Protocols;
using System.Net;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using GIDataBackend.DTOs;
using GIDataBackend.Services;

namespace GIDataBackend.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserService _userService;
        private readonly IConfiguration _config;
        private readonly ILogger<AuthService> _logger;

        public AuthService(IUserService userService, IConfiguration config, ILogger<AuthService> logger)
        {
            _userService = userService;
            _config = config;
            _logger = logger;
        }

        public async Task<(bool Success, UserDto? User, string? ErrorMessage)> AuthenticateAsync(string username, string password)
        {
            try
            {
                // 1) Check DB user exists
                var user = await _userService.GetByUsernameAsync(username);
                if (user == null)
                    return (false, null, "User not found");

                // 2) TEMPORARILY SKIP LDAP - just return success for any user in DB
                _logger.LogInformation("Temporarily bypassing LDAP for user {Username}", username);
                return (true, user, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AuthenticateAsync");
                throw; // This will help us see the exact stack trace
            }
        }

        public string GenerateJwtToken(UserDto user)
        {
            var jwtSection = _config.GetSection("Jwt");
            var key = jwtSection.GetValue<string>("Key") ?? jwtSection.GetValue<string>("SecretKey")!;
            var issuer = jwtSection.GetValue<string>("Issuer") ?? "GIDataBackend";
            var audience = jwtSection.GetValue<string>("Audience") ?? "GIDataPortal";
            var expiryMinutes = jwtSection.GetValue<int>("ExpiryMinutes", 60);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim("isAdmin", user.IsAdmin ? "true" : "false"),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())
            };
            if (!string.IsNullOrWhiteSpace(user.FirstName)) claims.Add(new Claim(ClaimTypes.GivenName, user.FirstName));
            if (!string.IsNullOrWhiteSpace(user.LastName)) claims.Add(new Claim(ClaimTypes.Surname, user.LastName));

            var keyBytes = Encoding.UTF8.GetBytes(key);
            var signingKey = new SymmetricSecurityKey(keyBytes);
            var creds = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer,
                audience,
                claims,
                expires: DateTime.UtcNow.AddMinutes(expiryMinutes),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}