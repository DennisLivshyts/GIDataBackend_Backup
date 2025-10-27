using Microsoft.AspNetCore.Mvc;
using GIDataBackend.Models;
using Microsoft.EntityFrameworkCore;
using GIDataBackend.Services;
using GIDataBackend.DTOs;
using GIDataBackend.Data;
using System.Security.Claims;

namespace GIDataBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GIDataController : ControllerBase
    {
        private readonly IGIDataService _giDataService;
        private readonly IGroupService _groupService;
        private readonly ILogger<GIDataController> _logger;
        private readonly GIDataContext _context;
        private readonly GIDataBackend.Services.IAuditService _audit;

        public GIDataController(IGIDataService giDataService, IGroupService groupService, ILogger<GIDataController> logger, GIDataContext context, GIDataBackend.Services.IAuditService audit)
        {
            _giDataService = giDataService;
            _groupService = groupService;
            _logger = logger;
            _context = context;
            _audit = audit;
        }

    // POST: api/GIData/list (was GET before; changed to POST for security)
    [HttpPost("list")]
    public async Task<ActionResult<IEnumerable<GIDataReportDto>>> GetAllReports([FromBody] GIDataBackend.DTOs.GetAllReportsRequest? request)
        {
            try
            {
        var userId = request?.UserId;
        IEnumerable<GIDataReport> reports;
        if (!string.IsNullOrWhiteSpace(userId))
                {
                    // Resolve string userId to numeric DB id (accept either an int id or a username)
                    int resolvedId;
                        if (int.TryParse(userId, out resolvedId))
                    {
                        reports = await _groupService.GetReportsForUserAsync(resolvedId);
                    }
                    else
                    {
                        // try to find by username
                        var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == userId);
                        if (user != null)
                        {
                            reports = await _groupService.GetReportsForUserAsync(user.Id);
                        }
                        else
                        {
                            // if we can't resolve the user, fall back to All
                            _logger.LogWarning("Could not resolve userId '{UserId}' to numeric id; falling back to All table", userId);
                            reports = await _giDataService.GetAllReportsAsync();
                        }
                    }
                }
                else
                {
                    // No userId query param provided. If the request is authenticated, try to resolve the id from the token/claims
                    if (User?.Identity?.IsAuthenticated == true)
                    {
                        try
                        {
                            // Look for common claim types that contain numeric user id
                            var claim = User.Claims.FirstOrDefault(c =>
                                c.Type == ClaimTypes.NameIdentifier ||
                                c.Type.EndsWith("/nameidentifier", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(c.Type, "id", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(c.Type, "userId", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(c.Type, "sub", StringComparison.OrdinalIgnoreCase));

                            if (claim != null)
                            {
                                _logger.LogInformation("GetAllReports: found claim {ClaimType}={ClaimValue}", claim.Type, claim.Value);
                                if (int.TryParse(claim.Value, out var principalId))
                                {
                                    _logger.LogInformation("GetAllReports: resolved numeric user id from claims: {UserId}", principalId);
                                    reports = await _groupService.GetReportsForUserAsync(principalId);
                                }
                                else
                                {
                                    // Try resolving the claim value as a username
                                    var username = claim.Value;
                                    _logger.LogInformation("GetAllReports: attempting to resolve claim value '{ClaimValue}' as username", username);
                                    var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
                                    if (user != null)
                                    {
                                        _logger.LogInformation("GetAllReports: resolved username '{Username}' to id {UserId}", username, user.Id);
                                        reports = await _groupService.GetReportsForUserAsync(user.Id);
                                    }
                                    else
                                    {
                                        _logger.LogInformation("GetAllReports: could not resolve claim value as username; falling back to All table");
                                        reports = await _giDataService.GetAllReportsAsync();
                                    }
                                }
                            }
                            else
                            {
                                _logger.LogInformation("GetAllReports: authenticated but no relevant claim found; falling back to All table");
                                reports = await _giDataService.GetAllReportsAsync();
                            }
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "GetAllReports: failed to resolve user id from claims; falling back to All table");
                            reports = await _giDataService.GetAllReportsAsync();
                        }
                    }
                    else
                    {
                        reports = await _giDataService.GetAllReportsAsync();
                    }
                }
                var reportDtos = reports.Select(MapToDto);
                // Debug: log sample impressions from domain and DTO for diagnosis
                try
                {
                    var sampleIds = new[] { 1, 2, 3, 10, 50 }; // small set of procedure IDs to always check; adjust as needed
                    var samples = reports.Where(r => sampleIds.Contains(r.ProcedureID)).Take(5).ToList();
                    foreach (var s in samples)
                    {
                        _logger.LogInformation("GetAllReports debug: sample domain ProcedureId={ProcedureId} Impressions='{Impr}'", s.ProcedureID, s.Impressions);
                    }
                    var dtoList = reportDtos.Take(5).ToList();
                    foreach (var d in dtoList)
                    {
                        _logger.LogInformation("GetAllReports debug: sample dto ProcedureId={ProcedureId} Impressions='{Impr}'", d.ProcedureID, d.Impressions);
                    }
                }
                catch { }
                // Audit: list reports
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "ListReports",
                        Entity = "Report",
                        EntityId = userId ?? string.Empty,
                        Details = $"Returned {reportDtos.Count()} reports",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }
                return Ok(reportDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all reports");
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/GIData/5
    [HttpPost("{procedureId}")]
        public async Task<ActionResult<GIDataReportDto>> GetReport(int procedureId)
        {
            try
            {
                var report = await _giDataService.GetReportByIdAsync(procedureId);
                if (report == null)
                {
                    return NotFound($"Report with Procedure ID {procedureId} not found");
                }
                // Debug: log the domain model Impressions for this report to diagnose missing data
                try
                {
                    _logger.LogInformation("GetReport debug: ProcedureId={ProcedureId} domain.Impressions='{Impr}'", procedureId, report?.Impressions);
                }
                catch { }
                // Audit: view report
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "ViewReport",
                        Entity = "Report",
                        EntityId = procedureId.ToString(),
                        Details = "Viewed report details",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }

                return Ok(MapToDto(report));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving report with Procedure ID {ProcedureId}", procedureId);
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/GIData/patient/123
    [HttpPost("patient/{patientId}")]
        public async Task<ActionResult<IEnumerable<GIDataReportDto>>> GetReportsByPatientId(int patientId)
        {
            try
            {
                var reports = await _giDataService.GetReportsByPatientIdAsync(patientId);
                var reportDtos = reports.Select(MapToDto);
                return Ok(reportDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving reports for patient ID {PatientId}", patientId);
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/GIData/mrn/12345
    [HttpPost("mrn/{mrn}")]
        public async Task<ActionResult<IEnumerable<GIDataReportDto>>> GetReportsByMRN(string mrn)
        {
            try
            {
                var reports = await _giDataService.GetReportsByMRNAsync(mrn);
                var reportDtos = reports.Select(MapToDto);
                return Ok(reportDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving reports for MRN {MRN}", mrn);
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/GIData/effective?userId=123
    [HttpPost("effective")]
    public async Task<IActionResult> GetEffectiveTable([FromBody] GIDataBackend.DTOs.EffectiveTableRequest? request)
        {
            try
            {
        var userId = request?.UserId;
        int resolvedId = 0;
        if (!string.IsNullOrWhiteSpace(userId) && int.TryParse(userId, out var parsed)) resolvedId = parsed;
                else if (User?.Identity?.IsAuthenticated == true)
                {
                    var claim = User.Claims.FirstOrDefault(c =>
                                c.Type == ClaimTypes.NameIdentifier ||
                                c.Type.EndsWith("/nameidentifier", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(c.Type, "id", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(c.Type, "userId", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(c.Type, "sub", StringComparison.OrdinalIgnoreCase));
                    if (claim != null) int.TryParse(claim.Value, out resolvedId);
                }

                if (resolvedId == 0) return Ok(new { resolvedUser = (int?)null, table = "tbl_GIData_Report_All", count = await _giDataService.GetAllReportsAsync().ContinueWith(t => t.Result.Count()) });

                var table = await _groupService.ResolveTableForUserAsync(resolvedId);
                // Count rows in chosen table
                var sql = $"SELECT COUNT(*) FROM {table}";
                var conn = _context.Database.GetDbConnection();
                await conn.OpenAsync();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = sql;
                var scalar = await cmd.ExecuteScalarAsync();
                int cnt = 0;
                if (scalar != null && scalar != DBNull.Value)
                {
                    cnt = Convert.ToInt32(scalar);
                }
                await conn.CloseAsync();

                return Ok(new { resolvedUser = resolvedId, table, count = cnt });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetEffectiveTable: error determining effective table");
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/GIData/procedure-type/Colonoscopy
    [HttpPost("procedure-type/{procedureType}")]
        public async Task<ActionResult<IEnumerable<GIDataReportDto>>> GetReportsByProcedureType(string procedureType)
        {
            try
            {
                var reports = await _giDataService.GetReportsByProcedureTypeAsync(procedureType);
                var reportDtos = reports.Select(MapToDto);
                return Ok(reportDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving reports for procedure type {ProcedureType}", procedureType);
                return StatusCode(500, "Internal server error");
            }
        }

    [HttpPost("health")]
        public IActionResult Health()
        {
            return Ok(new { 
                status = "API is running", 
                timestamp = DateTime.UtcNow,
                environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            });
        }

    [HttpPost("dbtest")]
        public async Task<IActionResult> TestDatabase()
        {
            try
            {
                // Test database connection through the service layer
                var reports = await _giDataService.GetAllReportsAsync();
                var count = reports.Count();
                
                return Ok(new { 
                    status = "Database connected successfully", 
                    recordCount = count,
                    timestamp = DateTime.UtcNow,
                    message = "Service layer and database are working correctly"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database connection test failed");
                return StatusCode(500, new { 
                    error = "Database connection failed",
                    message = ex.Message,
                    innerException = ex.InnerException?.Message,
                    stackTrace = ex.StackTrace?.Length > 500 ? ex.StackTrace.Substring(0, 500) + "..." : ex.StackTrace
                });
            }
        }

        // GET: api/GIData/facility/{facility}
    [HttpPost("facility/{facility}")]
        public async Task<ActionResult<IEnumerable<GIDataReportDto>>> GetReportsByFacility(string facility)
        {
            try
            {
                var reports = await _giDataService.GetReportsByFacilityAsync(facility);
                var reportDtos = reports.Select(MapToDto);
                return Ok(reportDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving reports for facility {Facility}", facility);
                return StatusCode(500, "Internal server error");
            }
        }

        // POST: api/GIData
        [HttpPost]
        public async Task<ActionResult<GIDataReportDto>> CreateReport(CreateGIDataReportDto createDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var report = MapFromCreateDto(createDto);
                var createdReport = await _giDataService.CreateReportAsync(report);
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "CreateReport",
                        Entity = "Report",
                        EntityId = createdReport.ProcedureID.ToString(),
                        Details = "Created report",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }
                return CreatedAtAction(nameof(GetReport), new { procedureId = createdReport.ProcedureID }, MapToDto(createdReport));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating report");
                return StatusCode(500, "Internal server error");
            }
        }

        // PUT: api/GIData/5
        [HttpPut("{procedureId}")]
        public async Task<IActionResult> UpdateReport(int procedureId, UpdateGIDataReportDto updateDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(ModelState);
                }

                var report = MapFromUpdateDto(updateDto);
                report.ProcedureID = procedureId;

                var updatedReport = await _giDataService.UpdateReportAsync(procedureId, report);
                if (updatedReport == null)
                {
                    return NotFound($"Report with Procedure ID {procedureId} not found");
                }

                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "UpdateReport",
                        Entity = "Report",
                        EntityId = procedureId.ToString(),
                        Details = "Updated report",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }

                return Ok(MapToDto(updatedReport));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating report with Procedure ID {ProcedureId}", procedureId);
                return StatusCode(500, "Internal server error");
            }
        }

        // DELETE: api/GIData/5
        [HttpDelete("{procedureId}")]
        public async Task<IActionResult> DeleteReport(int procedureId)
        {
            try
            {
                var result = await _giDataService.DeleteReportAsync(procedureId);
                if (!result)
                {
                    return NotFound($"Report with Procedure ID {procedureId} not found");
                }

                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "DeleteReport",
                        Entity = "Report",
                        EntityId = procedureId.ToString(),
                        Details = "Deleted report",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting report with Procedure ID {ProcedureId}", procedureId);
                return StatusCode(500, "Internal server error");
            }
        }

        // Helper methods for mapping between models and DTOs
        private static GIDataReportDto MapToDto(GIDataReport report)
        {
            return new GIDataReportDto
            {
                ProcedureID = report.ProcedureID,
                PatientId = report.PatientId,
                LastName = report.LastName,
                FirstName = report.FirstName,
                MRN = report.MRN,
                DOB = report.DOB,  // Now DateTime? to DateTime?
                ExamDate = report.ExamDate,
                ProcedureType = report.ProcedureType,
                Attending = report.Attending,
                ImageDirectory = report.ImageDirectory,
                ImageCount = report.ImageCount,  // Now int? to int?
                RPTImages = report.RPTImages,
                Report = report.Report,
                VideoDirectory = report.VideoDirectory,
                VideoCount = report.VideoCount,
                Facility = report.Facility,
                ImageFound = report.ImageFound,
                VideoFound = report.VideoFound,
                PDFFound = report.PDFFound,
                InfoFileFound = report.InfoFileFound,
                PDFDirectory = report.PDFDirectory,
                PDFFileName = report.PDFFileName,
                Department = report.Department,
                Impressions = string.IsNullOrWhiteSpace(report.Impressions) ? null : report.Impressions.Trim()
                ,
                // Preserve the original untrimmed DB value for UI to display when needed
                ImpressionsRaw = report.Impressions
            };
        }

        private static GIDataReport MapFromCreateDto(CreateGIDataReportDto dto)
        {
            return new GIDataReport
            {
                PatientId = dto.PatientId,
                LastName = dto.LastName,
                FirstName = dto.FirstName,
                MRN = dto.MRN,
                DOB = dto.DOB,  // DateTime? to DateTime?
                ExamDate = dto.ExamDate,
                ProcedureType = dto.ProcedureType,
                Attending = dto.Attending,
                ImageDirectory = dto.ImageDirectory,
                ImageCount = dto.ImageCount,  // short? to short?
                RPTImages = dto.RPTImages,
                Report = dto.Report,
                VideoDirectory = dto.VideoDirectory,
                VideoCount = dto.VideoCount,
                Facility = dto.Facility,
                ImageFound = dto.ImageFound,
                VideoFound = dto.VideoFound,
                PDFFound = dto.PDFFound,
                InfoFileFound = dto.InfoFileFound,
                PDFDirectory = dto.PDFDirectory,
                PDFFileName = dto.PDFFileName,
                Department = dto.Department,
                Impressions = dto.Impressions
            };
        }

        private static GIDataReport MapFromUpdateDto(UpdateGIDataReportDto dto)
        {
            return new GIDataReport
            {
                PatientId = dto.PatientId,
                LastName = dto.LastName,
                FirstName = dto.FirstName,
                MRN = dto.MRN,
                DOB = dto.DOB,  // Now DateTime? to DateTime?
                ExamDate = dto.ExamDate,
                ProcedureType = dto.ProcedureType,
                Attending = dto.Attending,
                ImageDirectory = dto.ImageDirectory,
                ImageCount = dto.ImageCount,  // Now int? to int?
                RPTImages = dto.RPTImages,
                Report = dto.Report,
                VideoDirectory = dto.VideoDirectory,
                VideoCount = dto.VideoCount,
                Facility = dto.Facility,
                ImageFound = dto.ImageFound,
                VideoFound = dto.VideoFound,
                PDFFound = dto.PDFFound,
                InfoFileFound = dto.InfoFileFound,
                PDFDirectory = dto.PDFDirectory,
                PDFFileName = dto.PDFFileName,
                Department = dto.Department,
                Impressions = dto.Impressions
            };
        }
    }
}