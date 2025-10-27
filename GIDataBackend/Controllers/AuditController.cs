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
    [HttpPost]
    public async Task<IActionResult> GetRecent([FromBody] GIDataBackend.DTOs.AuditQueryRequest? request)
        {
            try
            {
                var page = request?.Page ?? 1;
                var pageSize = request?.PageSize ?? 50;
                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 50;
                if (pageSize > 500) pageSize = 500;

                var q = _context.AuditEntries.AsQueryable();

                if (!string.IsNullOrWhiteSpace(request?.Username)) q = q.Where(a => a.Username == request.Username);
                if (!string.IsNullOrWhiteSpace(request?.FirstName)) { var f = request.FirstName.Trim().ToLower(); q = q.Where(a => (a.FirstName ?? string.Empty).ToLower().Contains(f)); }
                if (!string.IsNullOrWhiteSpace(request?.LastName)) { var l = request.LastName.Trim().ToLower(); q = q.Where(a => (a.LastName ?? string.Empty).ToLower().Contains(l)); }
                if (!string.IsNullOrWhiteSpace(request?.Entity)) q = q.Where(a => a.Entity == request.Entity);
                if (!string.IsNullOrWhiteSpace(request?.Action)) q = q.Where(a => a.Action == request.Action);
                if (!string.IsNullOrWhiteSpace(request?.Since) && DateTimeOffset.TryParse(request.Since, out var dt)) q = q.Where(a => a.Timestamp >= dt);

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
