using System;
using System.Linq;
using System.Threading.Tasks;
using GIDataBackend.Data;
using GIDataBackend.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace GIDataBackend.Services
{
    public class AuditService : IAuditService
    {
        private readonly GIDataContext _context;
        private readonly IHttpContextAccessor _http;

        // dedupe window in seconds
        private const int DedupeWindowSeconds = 2;

        public AuditService(GIDataContext context, IHttpContextAccessor http)
        {
            _context = context;
            _http = http;
        }

        public async Task RecordAsync(AuditEntry entry)
        {
            // Defensive: set timestamp if not provided
            if (entry.Timestamp == default) entry.Timestamp = DateTimeOffset.UtcNow;

            // Populate missing username/userid from HttpContext if available
            try
            {
                var ctx = _http?.HttpContext;
                if (ctx != null)
                {
                    // Prefer explicit claims when present
                    if (ctx.User?.Identity?.IsAuthenticated == true)
                    {
                        // Username from ClaimTypes.Name
                        if (string.IsNullOrWhiteSpace(entry.Username)) entry.Username = ctx.User.Identity?.Name;

                        // UserId from common claim types
                        if (entry.UserId == null || entry.UserId == 0)
                        {
                            var idClaim = ctx.User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier ||
                                                                             c.Type.EndsWith("/nameidentifier", StringComparison.OrdinalIgnoreCase) ||
                                                                             string.Equals(c.Type, "id", StringComparison.OrdinalIgnoreCase) ||
                                                                             string.Equals(c.Type, "userId", StringComparison.OrdinalIgnoreCase) ||
                                                                             string.Equals(c.Type, "sub", StringComparison.OrdinalIgnoreCase))?.Value;
                            if (int.TryParse(idClaim, out var parsed)) entry.UserId = parsed;
                        }

                        // First/Last name from claims if available
                        if (string.IsNullOrWhiteSpace(entry.FirstName)) entry.FirstName = ctx.User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.GivenName)?.Value;
                        if (string.IsNullOrWhiteSpace(entry.LastName)) entry.LastName = ctx.User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.Surname)?.Value;
                    }
                    // fill ip and user agent if missing
                    if (string.IsNullOrWhiteSpace(entry.IpAddress)) entry.IpAddress = ctx.Connection.RemoteIpAddress?.ToString();
                    if (string.IsNullOrWhiteSpace(entry.UserAgent) && ctx.Request?.Headers != null) entry.UserAgent = ctx.Request.Headers["User-Agent"].ToString();
                    // Fallback: allow client to pass auditUser/auditUserId as query params (best-effort, untrusted)
                    try
                    {
                        if (string.IsNullOrWhiteSpace(entry.Username) && ctx.Request?.Query != null && ctx.Request.Query.ContainsKey("auditUser"))
                        {
                            var au = ctx.Request.Query["auditUser"].ToString();
                            if (!string.IsNullOrWhiteSpace(au)) entry.Username = au;
                        }
                        if ((entry.UserId == null || entry.UserId == 0) && ctx.Request?.Query != null && ctx.Request.Query.ContainsKey("auditUserId"))
                        {
                            var auid = ctx.Request.Query["auditUserId"].ToString();
                            if (int.TryParse(auid, out var parsedId)) entry.UserId = parsedId;
                        }
                    }
                    catch { }
                }
            }
            catch { /* non-fatal */ }

            // If we still don't have first/last name but do have a UserId or Username, try to look up from DB
            try
            {
                if ((string.IsNullOrWhiteSpace(entry.FirstName) || string.IsNullOrWhiteSpace(entry.LastName)) && (entry.UserId != null || !string.IsNullOrWhiteSpace(entry.Username)))
                {
                    User? user = null;
                    if (entry.UserId != null)
                    {
                        user = await _context.Users.FirstOrDefaultAsync(u => u.Id == entry.UserId.Value);
                    }
                    if (user == null && !string.IsNullOrWhiteSpace(entry.Username))
                    {
                        user = await _context.Users.FirstOrDefaultAsync(u => u.Username == entry.Username);
                    }
                    if (user != null)
                    {
                        if (string.IsNullOrWhiteSpace(entry.Username)) entry.Username = user.Username;
                        if (string.IsNullOrWhiteSpace(entry.FirstName)) entry.FirstName = user.FirstName;
                        if (string.IsNullOrWhiteSpace(entry.LastName)) entry.LastName = user.LastName;
                        if (entry.UserId == null) entry.UserId = user.Id;
                    }
                }
            }
            catch { /* ignore DB lookup failures for auditing */ }

            // Dedupe: check for recent identical entry (same username or ip, same action/entity/entityid and details) within short window
            try
            {
                var windowStart = entry.Timestamp.AddSeconds(-DedupeWindowSeconds);
                var q = _context.AuditEntries.AsQueryable();
                q = q.Where(a => a.Timestamp >= windowStart && a.Action == entry.Action && a.Entity == entry.Entity && a.EntityId == entry.EntityId);
                if (!string.IsNullOrWhiteSpace(entry.Username)) q = q.Where(a => a.Username == entry.Username);
                else if (!string.IsNullOrWhiteSpace(entry.IpAddress)) q = q.Where(a => a.IpAddress == entry.IpAddress);

                var recent = await q.OrderByDescending(a => a.Timestamp).FirstOrDefaultAsync();
                if (recent != null)
                {
                    // if details match or are similar, skip insert
                    if (string.Equals((recent.Details ?? string.Empty).Trim(), (entry.Details ?? string.Empty).Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        return; // skip duplicate
                    }
                }
            }
            catch { /* ignore dedupe failure */ }

            _context.AuditEntries.Add(entry);
            await _context.SaveChangesAsync();
        }
    }
}
