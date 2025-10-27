using GIDataBackend.DTOs;
using GIDataBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GIDataBackend.Controllers
{
    [ApiController]
    [Route("api/admin/users")]
    // Uncomment and configure authorization after LDAP/JWT is in place:
    // [Authorize(Roles = "Admin")]
    public class AdminUsersController : ControllerBase
    {
        private readonly IUserService _service;
        private readonly GIDataBackend.Services.IAuditService _audit;
        public AdminUsersController(IUserService service, GIDataBackend.Services.IAuditService audit) { _service = service; _audit = audit; }

    // Explicit route to avoid ambiguous POST matches between list and create actions
    [HttpPost("list")]
    public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] UserCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var createdBy = User?.Identity?.Name ?? "system";
            try
            {
                var created = await _service.CreateAsync(dto, createdBy);
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "CreateUser",
                        Entity = "User",
                        EntityId = created.Username,
                        Details = $"User created by {createdBy}",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }

                return CreatedAtAction(nameof(GetAll), null, created);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{username}")]
        public async Task<IActionResult> Delete(string username)
        {
            var deleted = await _service.DeleteAsync(username);
            if (!deleted) return NotFound();
            try
            {
                var entry = new GIDataBackend.Models.AuditEntry
                {
                    Action = "DeleteUser",
                    Entity = "User",
                    EntityId = username,
                    Details = "Admin deleted user",
                    IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                    UserAgent = Request.Headers["User-Agent"].ToString()
                };
                if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                await _audit.RecordAsync(entry);
            }
            catch { }

            return NoContent();
        }

        [HttpPut("{username}")]
        public async Task<IActionResult> Update(string username, [FromBody] UserCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var updatedBy = User?.Identity?.Name ?? "system";
            try
            {
                var updated = await _service.UpdateAsync(username, dto, updatedBy);
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "UpdateUser",
                        Entity = "User",
                        EntityId = updated.Username,
                        Details = $"User updated by {updatedBy}",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }

                return Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }
    }
}