using Microsoft.AspNetCore.Mvc;
using GIDataBackend.DTOs;
using GIDataBackend.Services;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;
    private readonly ILogger<AuthController> _logger;
    private readonly GIDataBackend.Services.IAuditService _audit;

    public AuthController(IAuthService auth, ILogger<AuthController> logger, GIDataBackend.Services.IAuditService audit)
    {
        _auth = auth;
        _logger = logger;
        _audit = audit;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto dto)
    {
        try
        {
            _logger.LogInformation("=== LOGIN REQUEST RECEIVED ===");
            _logger.LogInformation("Timestamp: {Timestamp}", DateTime.UtcNow);
            _logger.LogInformation("Username: {Username}", dto?.Username ?? "NULL");
            _logger.LogInformation("Password provided: {HasPassword}", !string.IsNullOrEmpty(dto?.Password));
            _logger.LogInformation("Request Headers: {Headers}", string.Join(", ", Request.Headers.Select(h => $"{h.Key}:{h.Value}")));
            
            if (string.IsNullOrEmpty(dto?.Username) || string.IsNullOrEmpty(dto?.Password))
            {
                _logger.LogWarning("Login attempt with missing credentials");
                return BadRequest(new { message = "Missing username or password" });
            }

            _logger.LogInformation("Calling AuthService.AuthenticateAsync...");
            var (success, user, error) = await _auth.AuthenticateAsync(dto.Username, dto.Password);
            _logger.LogInformation("AuthService returned: Success={Success}, User={HasUser}, Error={Error}", 
                success, user != null, error);
            
            if (!success)
            {
                _logger.LogWarning("Authentication failed for user {Username}: {Error}", dto.Username, error);
                return Unauthorized(new { message = error });
            }

            _logger.LogInformation("Generating JWT token...");
            var token = _auth.GenerateJwtToken(user!);
            _logger.LogInformation("JWT token generated successfully, length: {TokenLength}", token?.Length ?? 0);
            
            _logger.LogInformation("Authentication successful for user {Username}", dto.Username);
            
            var response = new { 
                token, 
                user = new {
                    id = user.Id,
                    username = user.Username,
                    firstName = user.FirstName,
                    lastName = user.LastName,
                    email = user.Email,
                    isAdmin = user.IsAdmin,
                    title = user.Title
                }
            };
            
            _logger.LogInformation("Returning successful response");

            // Record login audit
            try
            {
                var entry = new GIDataBackend.Models.AuditEntry
                {
                    Username = user.Username,
                    UserId = user.Id,
                    Action = "Login",
                    Entity = "User",
                    EntityId = user.Id.ToString(),
                    IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = Request.Headers["User-Agent"].ToString(),
                    Details = "Successful login"
                };
                await _audit.RecordAsync(entry);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to record login audit");
            }

            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "=== UNHANDLED EXCEPTION IN LOGIN ===");
            _logger.LogError("Exception Type: {ExceptionType}", ex.GetType().Name);
            _logger.LogError("Exception Message: {Message}", ex.Message);
            _logger.LogError("Stack Trace: {StackTrace}", ex.StackTrace);
            
            if (ex.InnerException != null)
            {
                _logger.LogError("Inner Exception: {InnerException}", ex.InnerException.Message);
            }
            
            return StatusCode(500, new { 
                message = "Internal server error", 
                details = ex.Message,
                type = ex.GetType().Name
            });
        }
    }

    [HttpPost("ping")]
    public IActionResult Ping() 
    {
        try
        {
            _logger.LogInformation("Ping endpoint called at {Timestamp}", DateTime.UtcNow);
            return Ok(new { 
                status = "auth alive", 
                timestamp = DateTime.UtcNow,
                environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                machineName = Environment.MachineName
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception in ping endpoint");
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        try
        {
            var username = User?.Identity?.Name ?? Request.Headers["X-Username"].ToString();
            var userIdClaim = User?.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            int? userId = null;
            if (int.TryParse(userIdClaim, out var parsed)) userId = parsed;

            var entry = new GIDataBackend.Models.AuditEntry
            {
                Username = username,
                UserId = userId,
                Action = "Logout",
                Entity = "User",
                EntityId = userId?.ToString(),
                IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                UserAgent = Request.Headers["User-Agent"].ToString(),
                Details = "User requested logout"
            };
            try { await _audit.RecordAsync(entry); } catch (Exception ex) { _logger.LogWarning(ex, "Failed to record logout audit"); }

            return Ok(new { message = "Logged out" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Logout failed");
            return StatusCode(500, new { message = ex.Message });
        }
    }

    [HttpPost("test-config")]
    public IActionResult TestConfig([FromServices] IConfiguration config)
    {
        try
        {
            _logger.LogInformation("Testing configuration...");
            
            var result = new
            {
                timestamp = DateTime.UtcNow,
                connectionString = config.GetConnectionString("DefaultConnection") != null ? "Present" : "Missing",
                jwtKey = config["Jwt:SecretKey"] != null ? "Present" : "Missing",
                jwtIssuer = config["Jwt:Issuer"],
                jwtAudience = config["Jwt:Audience"],
                ldapHost = config["Ldap:Host"] ?? config["LDAP:Host"] ?? "Not configured",
                ldapEnabled = config["Ldap:Enabled"] ?? config["LDAP:Enabled"] ?? "Not set"
            };
            
            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Exception in test-config endpoint");
            return StatusCode(500, new { message = ex.Message });
        }
    }
}