using Microsoft.AspNetCore.Mvc;
using GIDataBackend.Data;
using Microsoft.EntityFrameworkCore;

namespace GIDataBackend.Controllers
{
    [ApiController]
    [Route("api/admin/audit")]
    public class AuditController : ControllerBase
    {
        private readonly GIDataContext _context;
        private readonly ILogger<AuditController> _logger;

        public AuditController(GIDataContext context, ILogger<AuditController> logger)
        {
            _context = context;
            _logger = logger;
        }

    // GET: api/admin/audit
    // Optional query params: page (1-based), pageSize, username, firstName, lastName, entity, action, since (ISO date)
    [HttpGet]
    public async Task<IActionResult> GetRecent([FromQuery] int page = 1, [FromQuery] int pageSize = 50, [FromQuery] string? username = null, [FromQuery] string? firstName = null, [FromQuery] string? lastName = null, [FromQuery] string? entity = null, [FromQuery] string? action = null, [FromQuery] string? since = null)
        {
            try
            {
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 50;
                if (pageSize > 500) pageSize = 500;

                var q = _context.AuditEntries.AsQueryable();

        if (!string.IsNullOrWhiteSpace(username)) q = q.Where(a => a.Username == username);
        if (!string.IsNullOrWhiteSpace(firstName)) { var f = firstName.Trim().ToLower(); q = q.Where(a => (a.FirstName ?? string.Empty).ToLower().Contains(f)); }
        if (!string.IsNullOrWhiteSpace(lastName)) { var l = lastName.Trim().ToLower(); q = q.Where(a => (a.LastName ?? string.Empty).ToLower().Contains(l)); }
                if (!string.IsNullOrWhiteSpace(entity)) q = q.Where(a => a.Entity == entity);
                if (!string.IsNullOrWhiteSpace(action)) q = q.Where(a => a.Action == action);
                if (!string.IsNullOrWhiteSpace(since) && DateTimeOffset.TryParse(since, out var dt)) q = q.Where(a => a.Timestamp >= dt);

                var total = await q.CountAsync();
                var items = await q.OrderByDescending(a => a.Timestamp).Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

                return Ok(new { total, page, pageSize, items });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to query audit entries");
                return StatusCode(500, new { message = ex.Message });
            }
        }
    }
}
