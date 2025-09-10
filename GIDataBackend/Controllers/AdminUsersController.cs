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
        public AdminUsersController(IUserService service) => _service = service;

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _service.GetAllAsync());

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] UserCreateDto dto)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);
            var createdBy = User?.Identity?.Name ?? "system";
            try
            {
                var created = await _service.CreateAsync(dto, createdBy);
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
            return NoContent();
        }
    }
}