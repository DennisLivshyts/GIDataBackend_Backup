using System;
using System.Linq;
using System.Threading.Tasks;
using GIDataBackend.Data;
using GIDataBackend.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;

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
                    // Additional fallbacks: headers and query params for username/first/last
                    try
                    {
                        if (string.IsNullOrWhiteSpace(entry.Username) && ctx.Request?.Headers != null)
                        {
                            var h = ctx.Request.Headers["X-Audit-User"].ToString();
                            if (!string.IsNullOrWhiteSpace(h)) entry.Username = h;
                        }
                        if ((entry.UserId == null || entry.UserId == 0) && ctx.Request?.Headers != null)
                        {
                            var h = ctx.Request.Headers["X-Audit-UserId"].ToString();
                            if (int.TryParse(h, out var parsedId)) entry.UserId = parsedId;
                        }

                        if (string.IsNullOrWhiteSpace(entry.FirstName) && ctx.Request?.Headers != null)
                        {
                            var h = ctx.Request.Headers["X-Audit-FirstName"].ToString();
                            if (!string.IsNullOrWhiteSpace(h)) entry.FirstName = h;
                        }
                        if (string.IsNullOrWhiteSpace(entry.LastName) && ctx.Request?.Headers != null)
                        {
                            var h = ctx.Request.Headers["X-Audit-LastName"].ToString();
                            if (!string.IsNullOrWhiteSpace(h)) entry.LastName = h;
                        }

                        // Query params fallbacks (auditUser/auditUserId handled earlier) — add auditFirst/auditLast
                        if (string.IsNullOrWhiteSpace(entry.FirstName) && ctx.Request?.Query != null && ctx.Request.Query.ContainsKey("auditFirst"))
                        {
                            var v = ctx.Request.Query["auditFirst"].ToString();
                            if (!string.IsNullOrWhiteSpace(v)) entry.FirstName = v;
                        }
                        if (string.IsNullOrWhiteSpace(entry.LastName) && ctx.Request?.Query != null && ctx.Request.Query.ContainsKey("auditLast"))
                        {
                            var v = ctx.Request.Query["auditLast"].ToString();
                            if (!string.IsNullOrWhiteSpace(v)) entry.LastName = v;
                        }
                    }
                    catch { }

                    // As a last resort, try to decode a Bearer JWT from Authorization header (no validation) to extract common claims
                    try
                    {
                        if ((string.IsNullOrWhiteSpace(entry.Username) || string.IsNullOrWhiteSpace(entry.FirstName) || string.IsNullOrWhiteSpace(entry.LastName) || (entry.UserId == null || entry.UserId == 0)) && ctx.Request?.Headers != null)
                        {
                            var auth = ctx.Request.Headers["Authorization"].ToString();
                            if (!string.IsNullOrWhiteSpace(auth) && auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                            {
                                var token = auth.Substring("Bearer ".Length).Trim();
                                var parts = token.Split('.');
                                if (parts.Length >= 2)
                                {
                                    var payload = parts[1];
                                    // Add padding for Base64
                                    switch (payload.Length % 4)
                                    {
                                        case 2: payload += "=="; break;
                                        case 3: payload += "="; break;
                                    }
                                    var bytes = Convert.FromBase64String(payload.Replace('-', '+').Replace('_', '/'));
                                    var json = Encoding.UTF8.GetString(bytes);
                                    using var doc = JsonDocument.Parse(json);
                                    var root = doc.RootElement;
                                    if (string.IsNullOrWhiteSpace(entry.Username))
                                    {
                                        if (root.TryGetProperty("name", out var nameProp)) entry.Username = nameProp.GetString();
                                        else if (root.TryGetProperty("preferred_username", out var pu)) entry.Username = pu.GetString();
                                        else if (root.TryGetProperty("upn", out var upn)) entry.Username = upn.GetString();
                                    }
                                    if (string.IsNullOrWhiteSpace(entry.FirstName))
                                    {
                                        if (root.TryGetProperty("given_name", out var gn)) entry.FirstName = gn.GetString();
                                        else if (root.TryGetProperty("givenName", out var gn2)) entry.FirstName = gn2.GetString();
                                    }
                                    if (string.IsNullOrWhiteSpace(entry.LastName))
                                    {
                                        if (root.TryGetProperty("family_name", out var fn)) entry.LastName = fn.GetString();
                                        else if (root.TryGetProperty("familyName", out var fn2)) entry.LastName = fn2.GetString();
                                    }
                                    if ((entry.UserId == null || entry.UserId == 0))
                                    {
                                        if (root.TryGetProperty("sub", out var sub) && int.TryParse(sub.GetString(), out var parsedSub)) entry.UserId = parsedSub;
                                        else if (root.TryGetProperty("id", out var idp) && int.TryParse(idp.GetString(), out var parsedId2)) entry.UserId = parsedId2;
                                    }
                                }
                            }
                        }
                    }
                    catch { }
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
