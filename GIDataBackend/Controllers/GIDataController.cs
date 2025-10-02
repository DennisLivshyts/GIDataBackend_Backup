using Microsoft.AspNetCore.Mvc;
using GIDataBackend.Models;
using GIDataBackend.Services;
using GIDataBackend.DTOs;

namespace GIDataBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GIDataController : ControllerBase
    {
        private readonly IGIDataService _giDataService;
        private readonly ILogger<GIDataController> _logger;

        public GIDataController(IGIDataService giDataService, ILogger<GIDataController> logger)
        {
            _giDataService = giDataService;
            _logger = logger;
        }

        // GET: api/GIData
        [HttpGet]
        public async Task<ActionResult<IEnumerable<GIDataReportDto>>> GetAllReports()
        {
            try
            {
                var reports = await _giDataService.GetAllReportsAsync();
                var reportDtos = reports.Select(MapToDto);
                return Ok(reportDtos);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving all reports");
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/GIData/5
        [HttpGet("{procedureId}")]
        public async Task<ActionResult<GIDataReportDto>> GetReport(int procedureId)
        {
            try
            {
                var report = await _giDataService.GetReportByIdAsync(procedureId);
                if (report == null)
                {
                    return NotFound($"Report with Procedure ID {procedureId} not found");
                }
                return Ok(MapToDto(report));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving report with Procedure ID {ProcedureId}", procedureId);
                return StatusCode(500, "Internal server error");
            }
        }

        // GET: api/GIData/patient/123
        [HttpGet("patient/{patientId}")]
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
        [HttpGet("mrn/{mrn}")]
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

        // GET: api/GIData/procedure-type/Colonoscopy
        [HttpGet("procedure-type/{procedureType}")]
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

        [HttpGet("health")]
        public IActionResult Health()
        {
            return Ok(new { 
                status = "API is running", 
                timestamp = DateTime.UtcNow,
                environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")
            });
        }

        [HttpGet("dbtest")]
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
        [HttpGet("facility/{facility}")]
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
                Impressions = report.Impressions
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