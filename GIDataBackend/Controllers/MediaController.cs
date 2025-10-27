using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using GIDataBackend.Configuration;
using GIDataBackend.Services;
using System.IO;
using System.Linq;

namespace GIDataBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MediaController : ControllerBase
    {
        private readonly MediaSettings _mediaSettings;
        private readonly IGIDataService _giDataService;
        private readonly FileExtensionContentTypeProvider _contentTypeProvider;
    private readonly ILogger<MediaController> _logger;
    private readonly GIDataBackend.Services.IAuditService _audit;

        public MediaController(
            IOptions<MediaSettings> mediaSettings,
            IGIDataService giDataService,
            ILogger<MediaController> logger,
            GIDataBackend.Services.IAuditService audit)
        {
            _mediaSettings = mediaSettings.Value;
            _giDataService = giDataService;
            _logger = logger;
            _audit = audit;
            _contentTypeProvider = new FileExtensionContentTypeProvider();
        }

        // Resolve a database/UNC path to a local filesystem path using ImageBasePath/VideoBasePath if present
        private string? ResolveLocalPath(string dbPath, bool forVideo = false)
        {
            if (string.IsNullOrWhiteSpace(dbPath)) return null;

            // Log entry for debugging
            _logger?.LogDebug("ResolveLocalPath called with dbPath='{DbPath}', forVideo={ForVideo}", dbPath, forVideo);

            // If the DB path already looks like an absolute or UNC path, normalize separators and return it
            // This preserves segments like "Pentax\PDF\2023" when the DB stores a full UNC.
            if (dbPath.StartsWith("\\\\") || dbPath.StartsWith("//") || Path.IsPathRooted(dbPath))
            {
                var normalizedUnc = dbPath.Replace('/', Path.DirectorySeparatorChar)
                                          .Replace('\\', Path.DirectorySeparatorChar)
                                          .TrimEnd(Path.DirectorySeparatorChar);
                _logger?.LogDebug("ResolveLocalPath: detected absolute/UNC path. normalized='{Normalized}'", normalizedUnc);
                // If this UNC references a known server/share that we host locally (legacy UNC),
                // map it into the configured ImageBasePath/VideoBasePath so the API can access files
                // stored on a local drive (e.g. D:\Pentax\...)
                try
                {
                    // Example UNC roots we may need to map: \\MBENDOWAP001\Pentax\... or \\MBENDOWAP001\Video\...
                    // Normalize a couple of known share roots and map them into the configured base paths.
                    var serverRoot = "\\\\MBENDOWAP001"; // literal \\\\MBENDOWAP001

                    // Helper to attempt mapping when normalizedUnc starts with a known prefix
                    string? TryMap(string prefixShareName, string? basePath)
                    {
                        if (string.IsNullOrWhiteSpace(basePath)) return null;
                        var uncPrefixFull = serverRoot + Path.DirectorySeparatorChar + prefixShareName;
                        if (normalizedUnc.StartsWith(uncPrefixFull, StringComparison.OrdinalIgnoreCase))
                        {
                            var relative = normalizedUnc.Substring(uncPrefixFull.Length).TrimStart(Path.DirectorySeparatorChar);
                            var baseTrimmed = basePath.TrimEnd(Path.DirectorySeparatorChar);
                            var mapped1 = Path.Combine(baseTrimmed, relative ?? string.Empty);
                            var mapped2 = Path.Combine(baseTrimmed, prefixShareName, relative ?? string.Empty);

                            // Prefer a mapping that actually exists on disk
                            try
                            {
                                if (Directory.Exists(mapped1) || System.IO.File.Exists(mapped1)) return mapped1;
                                if (Directory.Exists(mapped2) || System.IO.File.Exists(mapped2)) return mapped2;
                            }
                            catch { }

                            // If neither exists, return the primary mapping (preserve prior behavior)
                            return mapped1;
                        }
                        return null;
                    }

                    // Try mapping common image share names
                    var mappedImage = TryMap("Pentax", _mediaSettings?.ImageBasePath);
                    if (!forVideo && mappedImage != null)
                    {
                        _logger?.LogInformation("ResolveLocalPath: mapped UNC '{UNC}' -> '{Mapped}' using ImageBasePath", normalizedUnc, mappedImage);
                        return mappedImage;
                    }

                    // Try mapping common video share names
                    var mappedVideo = TryMap("Video", _mediaSettings?.VideoBasePath);
                    if (forVideo && mappedVideo != null)
                    {
                        _logger?.LogInformation("ResolveLocalPath: mapped UNC '{UNC}' -> '{Mapped}' using VideoBasePath", normalizedUnc, mappedVideo);
                        return mappedVideo;
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "ResolveLocalPath: mapping UNC to local base path failed for '{DbPath}'", dbPath);
                }

                return normalizedUnc;
            }

            // Normalize slashes and trim leading separators for non-rooted DB paths
            var normalized = dbPath.Replace('\\', Path.DirectorySeparatorChar)
                                   .Replace('/', Path.DirectorySeparatorChar)
                                   .TrimStart(Path.DirectorySeparatorChar);

            // If the first segment is the server name (e.g. "MBENDOWAP001"), drop it
            var parts = normalized.Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1 && parts[0].Equals("MBENDOWAP001", StringComparison.OrdinalIgnoreCase))
            {
                normalized = string.Join(Path.DirectorySeparatorChar.ToString(), parts.Skip(1));
            }

            // Choose base path based on media type (video vs image) and fall back to BasePath.
            string basePath;
            if (forVideo)
            {
                basePath = !string.IsNullOrWhiteSpace(_mediaSettings?.VideoBasePath)
                    ? _mediaSettings.VideoBasePath
                    : _mediaSettings?.BasePath ?? string.Empty;
            }
            else
            {
                basePath = !string.IsNullOrWhiteSpace(_mediaSettings?.ImageBasePath)
                    ? _mediaSettings.ImageBasePath
                    : _mediaSettings?.BasePath ?? string.Empty;
            }

            var candidate = Path.Combine(basePath, normalized);
            _logger?.LogDebug("ResolveLocalPath: basePath='{BasePath}' normalized='{Normalized}' candidate='{Candidate}'", basePath, normalized, candidate);
            return candidate;
        }

    [HttpPost("serve-video")]
        public async Task<IActionResult> ServeVideo([FromBody] GIDataBackend.DTOs.ServeVideoRequest request)
        {
            string path = request?.Path ?? string.Empty;
            try
            {
                _logger.LogInformation("ServeVideo called with path: {Path}", path);

                var fullPath = ResolveLocalPath(path ?? string.Empty, forVideo: true);

                // If the exact file doesn't exist, try different video formats
                if (!System.IO.File.Exists(fullPath))
                {
                    var directory = Path.GetDirectoryName(fullPath);
                    var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fullPath);
                    var extensions = new[] { ".mp4", ".avi", ".mov", ".wmv" };

                    foreach (var ext in extensions)
                    {
                        var altPath = Path.Combine(directory ?? string.Empty, fileNameWithoutExt + ext);
                        if (System.IO.File.Exists(altPath))
                        {
                            fullPath = altPath;
                            break;
                        }
                    }
                }

                if (!System.IO.File.Exists(fullPath))
                {
                    _logger.LogWarning("Video file not found: {FullPath}", fullPath);
                    return NotFound($"Video file not found: {fullPath}");
                }

                _logger.LogInformation("Serving video file: {FullPath}", fullPath);

                // Audit: video view/download
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "ViewMedia",
                        Entity = "Video",
                        EntityId = Path.GetFileName(fullPath),
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString(),
                        Details = $"Served video path={fullPath}"
                    };
                    if (User?.Identity?.IsAuthenticated == true)
                    {
                        entry.Username = User.Identity.Name;
                        var idClaim = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                        if (int.TryParse(idClaim, out var uid)) entry.UserId = uid;
                    }
                    await _audit.RecordAsync(entry);
                }
                catch (Exception ex) { _logger.LogWarning(ex, "Failed to record media audit"); }

                var extension = Path.GetExtension(fullPath).ToLower();
                var contentType = extension switch
                {
                    ".mp4" => "video/mp4",
                    ".avi" => "video/x-msvideo",
                    ".mov" => "video/quicktime",
                    ".wmv" => "video/x-ms-wmv",
                    _ => "video/x-msvideo"
                };

                var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                return File(fileStream, contentType, enableRangeProcessing: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error serving video: {Path}", path);
                return StatusCode(500, $"Error serving video: {ex.Message}");
            }
        }

        // GET: api/media/images/{procedureId}
    [HttpPost("images/{procedureId}")]
        public async Task<IActionResult> GetImagesForProcedure(int procedureId)
        {
            try
            {
                var report = await _giDataService.GetReportByIdAsync(procedureId);
                if (report == null || string.IsNullOrWhiteSpace(report.ImageDirectory))
                {
                    _logger.LogWarning("No image directory for procedure {Id}", procedureId);
                    return NotFound(new { images = Array.Empty<object>() });
                }

                string dbPath = report.ImageDirectory.Trim();
                var candidateDir = ResolveLocalPath(dbPath ?? string.Empty, forVideo: false);

                _logger.LogInformation("Getting images for procedure {Id}. DB path='{DbPath}', mappedDir='{Dir}'", procedureId, dbPath, candidateDir);

                if (!Directory.Exists(candidateDir))
                {
                    _logger.LogWarning("Mapped image directory does not exist: {Dir}", candidateDir);
                    return NotFound(new { images = Array.Empty<object>() });
                }

                var allowedExt = _mediaSettings.AllowedImageExtensions?.Select(e => e.ToLower()).ToArray() ?? Array.Empty<string>();

                var files = Directory.EnumerateFiles(candidateDir)
                    .Select(f => new FileInfo(f))
                    .Where(fi =>
                    {
                        if (allowedExt.Length == 0) return true;
                        var ext = Path.GetExtension(fi.Name).ToLower();
                        return allowedExt.Contains(ext);
                    })
                    .OrderBy(fi => fi.Name)
                    .ToArray();

                // Build optional audit query suffix from current user (best-effort)
                string auditSuffix = string.Empty;
                try {
                    if (User?.Identity?.IsAuthenticated == true)
                    {
                        var name = Uri.EscapeDataString(User.Identity.Name ?? string.Empty);
                        var idClaim = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
                        var idPart = string.Empty;
                        if (int.TryParse(idClaim, out var pid)) idPart = $"&auditUserId={pid}";
                        if (!string.IsNullOrWhiteSpace(name)) auditSuffix = $"?auditUser={name}{idPart}";
                    }
                } catch { }

                var images = files.Select(fi =>
                {
                    var encodedName = Uri.EscapeDataString(fi.Name);
                    var url = $"/api/media/image/{procedureId}/{encodedName}{auditSuffix}";
                    return new
                    {
                        url,
                        fileName = fi.Name,
                        fileSize = fi.Length,
                        lastModified = fi.LastWriteTimeUtc
                    };
                }).ToList();

                // Audit: listed images for procedure
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "ListMedia",
                        Entity = "Image",
                        EntityId = procedureId.ToString(),
                        Details = $"Listed {images.Count} images",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }

                return Ok(new { images });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enumerating images for procedure {Id}", procedureId);
                return StatusCode(500, $"Error enumerating images: {ex.Message}");
            }
        }

        /// <summary>
        /// Get a specific image file for a procedure
        /// </summary>
    [HttpPost("image/{procedureId}/{fileName}")]
        public async Task<IActionResult> GetImage(int procedureId, string fileName)
        {
            try
            {
                var report = await _giDataService.GetReportByIdAsync(procedureId);
                if (report == null)
                {
                    _logger.LogWarning("GetImage: Report not found for procedure {ProcedureId}", procedureId);
                    return NotFound();
                }

                var dbPath = report.ImageDirectory;
                var dir = ResolveLocalPath(dbPath ?? string.Empty);
                _logger.LogInformation("GetImage called for procedure {ProcedureId}. DB path='{DbPath}', resolvedDir='{Dir}', requestedFile='{FileName}'", procedureId, dbPath, dir, fileName);

                if (string.IsNullOrWhiteSpace(dir))
                {
                    _logger.LogWarning("GetImage: Resolved directory is empty for procedure {ProcedureId}", procedureId);
                    return NotFound();
                }

                // Decode URL-encoded fileName
                var decodedFileName = Uri.UnescapeDataString(fileName);
                var candidateFullPath = Path.Combine(dir, decodedFileName);
                _logger.LogInformation("GetImage: Candidate full path: {FullPath}", candidateFullPath);

                // Try simple fallbacks
                if (!System.IO.File.Exists(candidateFullPath))
                {
                    _logger.LogInformation("GetImage: File not found at candidate path: {FullPath}", candidateFullPath);

                    // Try replacing + with space
                    var alt = Path.Combine(dir, decodedFileName.Replace('+', ' '));
                    if (System.IO.File.Exists(alt))
                    {
                        candidateFullPath = alt;
                        _logger.LogInformation("GetImage: Found file after replacing '+' with space: {AltPath}", alt);
                    }
                }

                // Case-insensitive lookup as last resort
                if (!System.IO.File.Exists(candidateFullPath))
                {
                    if (Directory.Exists(dir))
                    {
                        var files = Directory.EnumerateFiles(dir);
                        var match = files.FirstOrDefault(f => string.Equals(Path.GetFileName(f), decodedFileName, StringComparison.OrdinalIgnoreCase));
                        if (!string.IsNullOrEmpty(match))
                        {
                            candidateFullPath = match;
                            _logger.LogInformation("GetImage: Found file via case-insensitive match: {Match}", match);
                        }
                    }
                }

                if (!System.IO.File.Exists(candidateFullPath))
                {
                    _logger.LogWarning("GetImage: File still not found for procedure {ProcedureId}. Tried path: {FullPath}", procedureId, candidateFullPath);
                    return NotFound();
                }

                var ext = Path.GetExtension(candidateFullPath)?.ToLowerInvariant();
                string contentType = ext switch
                {
                    ".jpg" or ".jpeg" => "image/jpeg",
                    ".png" => "image/png",
                    ".gif" => "image/gif",
                    ".bmp" => "image/bmp",
                    ".tif" or ".tiff" => "image/tiff",
                    _ => "application/octet-stream"
                };

                var bytes = System.IO.File.ReadAllBytes(candidateFullPath);
                _logger.LogInformation("GetImage: Serving file {FullPath} ({Length} bytes)", candidateFullPath, bytes.Length);
                // Audit: image view/download
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "ViewMedia",
                        Entity = "Image",
                        EntityId = Path.GetFileName(candidateFullPath),
                        Details = $"Served image for procedure {procedureId}",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }

                return File(bytes, contentType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetImage: Error serving image for procedure {ProcedureId}, file {FileName}", procedureId, fileName);
                return StatusCode(500, $"Error serving image: {ex.Message}");
            }
        }

        // audit inside GetImage success path: we already have return File(bytes,...). To avoid duplicating code, insert audit before that return above.

    [HttpPost("image/legacy")]
        public IActionResult GetImageLegacy([FromBody] GIDataBackend.DTOs.GetImageLegacyRequest request)
        {
            var filePath = request?.FilePath ?? string.Empty;
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return BadRequest("filePath is required");
            }

            var decoded = Uri.UnescapeDataString(filePath);
            _logger?.LogInformation("GetImageLegacy called with path: {Path}", decoded);

            string? candidate = null;

            // If the decoded path is already an absolute path and exists, use it
            if (Path.IsPathRooted(decoded) && System.IO.File.Exists(decoded))
            {
                candidate = decoded;
            }
            else
            {
                // Strip a leading server prefix if present (e.g. \\MBENDOWAP001\)
                var clean = decoded;
                if (clean.StartsWith("\\\\MBENDOWAP001\\", StringComparison.OrdinalIgnoreCase))
                {
                    clean = clean.Substring("\\\\MBENDOWAP001\\".Length);
                }
                else if (clean.StartsWith("//MBENDOWAP001/", StringComparison.OrdinalIgnoreCase))
                {
                    clean = clean.Substring("//MBENDOWAP001/".Length);
                }

                // Try resolving via configured base paths
                var resolved = ResolveLocalPath(clean ?? string.Empty, forVideo: false);
                if (!string.IsNullOrWhiteSpace(resolved))
                {
                    // If resolved points to a file, use it
                    if (System.IO.File.Exists(resolved))
                    {
                        candidate = resolved;
                    }
                    else
                    {
                        // If resolved is a directory, try to find the filename within
                        var filename = Path.GetFileName(decoded);
                        if (!string.IsNullOrWhiteSpace(filename) && Directory.Exists(resolved))
                        {
                            var match = Directory.EnumerateFiles(resolved).FirstOrDefault(f => string.Equals(Path.GetFileName(f), filename, StringComparison.OrdinalIgnoreCase));
                            if (!string.IsNullOrEmpty(match)) candidate = match;
                        }
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(candidate) || !System.IO.File.Exists(candidate))
            {
                _logger?.LogWarning("GetImageLegacy: file not found for path {Path}", filePath);
                return NotFound();
            }

            var ext = Path.GetExtension(candidate)?.ToLowerInvariant();
            string contentType = ext switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".gif" => "image/gif",
                ".bmp" => "image/bmp",
                ".tif" or ".tiff" => "image/tiff",
                _ => "application/octet-stream"
            };

            var bytes = System.IO.File.ReadAllBytes(candidate);
            return File(bytes, contentType);
        }
        // GET: api/media/pdfs/{procedureId}
    [HttpPost("pdfs/{procedureId}")]
        public async Task<IActionResult> GetPdfsForProcedure(int procedureId)
        {
            try
            {
                var report = await _giDataService.GetReportByIdAsync(procedureId);
                if (report == null)
                {
                    _logger.LogWarning("No report found for procedure {Id}", procedureId);
                    return NotFound(new { pdfs = Array.Empty<object>() });
                }

                // The PDF table in your DB stores PDF paths under PDF_Directory which may be UNC paths.
                // Try to query the GIDataPdfs table if available via the service.
                // As a fallback, look for PDFs under the report.ImageDirectory/VideoDirectory directory mapping.

                // Prefer PDF_Directory and PDF_FileName stored on the report itself
                var dbPath = report.PDFDirectory ?? report.ImageDirectory ?? report.VideoDirectory;
                var explicitFileName = report.PDFFileName;

                // If the report explicitly lists a PDF filename and directory, return that single result
                if (!string.IsNullOrWhiteSpace(dbPath) && !string.IsNullOrWhiteSpace(explicitFileName))
                {
                    var hostBase = $"{Request.Scheme}://{Request.Host.Value}";
                    string url;
                    // If the stored path is an absolute/UNC path, use pdf-by-path so server resolves it directly
                    if (dbPath.StartsWith("\\\\") || dbPath.StartsWith("//") || Path.IsPathRooted(dbPath))
                    {
                        var encoded = Uri.EscapeDataString(Path.Combine(dbPath, explicitFileName));
                        url = $"{hostBase}/api/media/pdf-by-path?procedureId={procedureId}&path={encoded}";
                    }
                    else
                    {
                        url = $"{hostBase}/api/media/pdf/{procedureId}/{Uri.EscapeDataString(explicitFileName)}";
                    }

                    return Ok(new
                    {
                        pdfs = new[] {
                            new {
                                title = explicitFileName,
                                fileName = explicitFileName,
                                path = dbPath,
                                url
                            }
                        }
                    });
                }
                if (string.IsNullOrWhiteSpace(dbPath))
                {
                    _logger.LogWarning("GetPdfsForProcedure: No PDF directory configured for procedure {Id}", procedureId);
                    return NotFound(new { pdfs = Array.Empty<object>() });
                }
                var candidateDir = ResolveLocalPath(dbPath ?? string.Empty);
                if (string.IsNullOrWhiteSpace(candidateDir) || !Directory.Exists(candidateDir))
                {
                    _logger.LogWarning("Mapped PDF directory does not exist: {Dir}", candidateDir);
                    return NotFound(new { pdfs = Array.Empty<object>() });
                }

                var pdfFiles = Directory.EnumerateFiles(candidateDir)
                    .Where(f => _mediaSettings.AllowedPdfExtensions.Contains(Path.GetExtension(f).ToLower()))
                    .Select(f => new FileInfo(f))
                    .OrderBy(fi => fi.Name)
                    .ToArray();

                // attach audit suffix if we have a current user
                string pdfAuditSuffix = string.Empty;
                try { if (User?.Identity?.IsAuthenticated == true) { var nm = Uri.EscapeDataString(User.Identity.Name ?? string.Empty); var idClaim = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; var idPart = int.TryParse(idClaim, out var pid) ? $"?auditUserId={pid}" : ""; if (!string.IsNullOrWhiteSpace(nm)) pdfAuditSuffix = $"?auditUser={nm}{(idPart.StartsWith("?")? idPart.Replace("?","&") : idPart)}"; } } catch {}

                var results = pdfFiles.Select(fi => new
                {
                    fileName = fi.Name,
                    fileSize = fi.Length,
                    lastModified = fi.LastWriteTimeUtc,
                    url = $"/api/media/pdf/{procedureId}/{Uri.EscapeDataString(fi.Name)}{pdfAuditSuffix}"
                }).ToList();

                return Ok(new { pdfs = results });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error enumerating PDFs for procedure {Id}", procedureId);
                return StatusCode(500, $"Error enumerating PDFs: {ex.Message}");
            }
        }

        // GET: api/media/pdf/{procedureId}/{fileName}
        // Use a catch-all for fileName to allow dots and slashes if necessary
    [HttpPost("pdf/{procedureId}/{*fileName}")]
        public async Task<IActionResult> GetPdf(int procedureId, string fileName)
        {
            try
            {
                var report = await _giDataService.GetReportByIdAsync(procedureId);
                if (report == null)
                {
                    _logger.LogWarning("GetPdf: Report not found for procedure {ProcedureId}", procedureId);
                    return NotFound();
                }

                // Prefer PDF_Directory on the report. Fall back to ImageDirectory/VideoDirectory
                var dbPath = report.PDFDirectory ?? report.ImageDirectory ?? report.VideoDirectory ?? string.Empty;
                var dir = ResolveLocalPath(dbPath ?? string.Empty);

                var decoded = Uri.UnescapeDataString(fileName ?? string.Empty);

                // If ResolveLocalPath returned a path that points directly to a file (common when
                // PDFDirectory contains the full UNC including filename), serve that file directly
                // rather than treating the resolved path as a directory and combining fileName again.
                try
                {
                    if (!string.IsNullOrWhiteSpace(dir) && System.IO.File.Exists(dir))
                    {
                        _logger.LogInformation("GetPdf: Resolved path is a file. Serving directly: {Dir}", dir);
                        var fileStreamDirect = new FileStream(dir, FileMode.Open, FileAccess.Read, FileShare.Read);
                        if (!_contentTypeProvider.TryGetContentType(dir, out var contentTypeDirect) || string.IsNullOrWhiteSpace(contentTypeDirect))
                        {
                            contentTypeDirect = "application/pdf";
                        }
                        return File(fileStreamDirect, contentTypeDirect, Path.GetFileName(dir));
                    }
                }
                catch (UnauthorizedAccessException uaEx)
                {
                    _logger.LogError(uaEx, "GetPdf: Unauthorized access to resolved file {Dir}", dir);
                    return StatusCode(500, "Unauthorized to access PDF file");
                }

                if (string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir))
                {
                    _logger.LogWarning("GetPdf: Resolved directory is invalid for procedure {ProcedureId}: {Dir}", procedureId, dir);
                    return NotFound();
                }
                _logger.LogInformation("GetPdf: procedure={ProcedureId} requestedFile='{FileName}' decoded='{Decoded}' dbPath='{DbPath}' resolvedDir='{Dir}'", procedureId, fileName, decoded, dbPath, dir);

                string? candidateFullPath = null;
                try
                {
                    // If the decoded value appears to be an absolute path, try it first
                    if (!string.IsNullOrWhiteSpace(decoded) && Path.IsPathRooted(decoded) && System.IO.File.Exists(decoded))
                    {
                        candidateFullPath = decoded;
                    }
                    else
                    {
                        candidateFullPath = Path.Combine(dir, decoded);
                        _logger.LogDebug("GetPdf: initial candidate path: {Candidate}", candidateFullPath);

                        if (!System.IO.File.Exists(candidateFullPath))
                        {
                            // Try case-insensitive match within directory as a fallback
                            var match = Directory.EnumerateFiles(dir).FirstOrDefault(f => string.Equals(Path.GetFileName(f), decoded, StringComparison.OrdinalIgnoreCase));
                            if (!string.IsNullOrEmpty(match))
                            {
                                candidateFullPath = match;
                                _logger.LogDebug("GetPdf: found case-insensitive match: {Match}", match);
                            }
                        }
                    }

                    if (string.IsNullOrWhiteSpace(candidateFullPath) || !System.IO.File.Exists(candidateFullPath))
                    {
                        _logger.LogWarning("GetPdf: PDF file not found for procedure {ProcedureId}, requested '{Requested}', tried: {Candidate}", procedureId, fileName, candidateFullPath);
                        return NotFound();
                    }

                    // Stream the file instead of buffering entirely into memory
                    var fileStream = new FileStream(candidateFullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    if (!_contentTypeProvider.TryGetContentType(candidateFullPath, out var contentType) || string.IsNullOrWhiteSpace(contentType))
                    {
                        contentType = "application/pdf";
                    }

                    _logger.LogInformation("GetPdf: Serving file {Path} size={Size}", candidateFullPath, new FileInfo(candidateFullPath).Length);
                    // Audit: pdf view/download
                    try
                    {
                        var entry = new GIDataBackend.Models.AuditEntry
                        {
                            Action = "ViewMedia",
                            Entity = "PDF",
                            EntityId = Path.GetFileName(candidateFullPath),
                            Details = $"Served PDF for procedure {procedureId}",
                            IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                            UserAgent = Request.Headers["User-Agent"].ToString()
                        };
                        if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                        await _audit.RecordAsync(entry);
                    }
                    catch { }

                    return File(fileStream, contentType, Path.GetFileName(candidateFullPath));
                }
                catch (UnauthorizedAccessException uaEx)
                {
                    _logger.LogError(uaEx, "GetPdf: Unauthorized access to file {Candidate}", candidateFullPath);
                    return StatusCode(500, "Unauthorized to access PDF file");
                }
                catch (IOException ioEx)
                {
                    _logger.LogError(ioEx, "GetPdf: IO error while accessing file {Candidate}", candidateFullPath);
                    return StatusCode(500, $"IO error accessing PDF: {ioEx.Message}");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetPdf: Error serving PDF for procedure {ProcedureId}, file {FileName}", procedureId, fileName);
                return StatusCode(500, $"Error serving PDF: {ex.Message}");
            }
        }

    [HttpPost("video/{**filePath}")]
        public IActionResult GetVideoLegacy(string filePath)
        {
            try
            {
                var fullPath = ResolveLocalPath(filePath ?? string.Empty, forVideo: true);

                if (!System.IO.File.Exists(fullPath))
                {
                    var directory = Path.GetDirectoryName(fullPath);
                    var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fullPath);

                    if (directory != null)
                    {
                        foreach (var ext in _mediaSettings.AllowedVideoExtensions)
                        {
                            var altPath = Path.Combine(directory, fileNameWithoutExt + ext);
                            if (System.IO.File.Exists(altPath))
                            {
                                fullPath = altPath;
                                break;
                            }
                        }

                        if (!System.IO.File.Exists(fullPath) && Directory.Exists(directory))
                        {
                            var videoFiles = Directory.GetFiles(directory)
                                .Where(f => _mediaSettings.AllowedVideoExtensions.Contains(Path.GetExtension(f).ToLower()))
                                .ToArray();

                            if (videoFiles.Length > 0)
                            {
                                fullPath = videoFiles[0];
                            }
                        }
                    }
                }

                if (!System.IO.File.Exists(fullPath))
                {
                    return NotFound($"Video not found: {filePath}");
                }

                var fileStream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);

                if (_contentTypeProvider.TryGetContentType(fullPath, out var contentType))
                {
                    return File(fileStream, contentType, enableRangeProcessing: true);
                }

                return File(fileStream, "video/mp4", enableRangeProcessing: true);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error serving legacy video {FilePath}", filePath);
                return StatusCode(500, $"Error serving video: {ex.Message}");
            }
        }

        /// <summary>
        /// GET: api/media/pdf-by-path?procedureId={id}&path={encodedDbPath}
        /// Stream a PDF by passing the DB/UNC path (encoded). This supports DB rows that store full UNC paths.
        /// </summary>
    [HttpPost("pdf-by-path")]
    public async Task<IActionResult> GetPdfByPath([FromBody] GIDataBackend.DTOs.PdfByPathRequest request)
        {
            var procedureId = request?.ProcedureId ?? 0;
            var path = request?.Path ?? string.Empty;
            try
            {
                if (string.IsNullOrWhiteSpace(path)) return BadRequest("path is required");

                var decoded = Uri.UnescapeDataString(path);
                _logger.LogInformation("GetPdfByPath: procedure={ProcedureId} requestedDbPath={Path}", procedureId, decoded);

                // Resolve the DB path to local filesystem path
                var candidate = ResolveLocalPath(decoded ?? string.Empty);

                // If ResolveLocalPath didn't produce a file, maybe the DB path already included filename
                if (string.IsNullOrWhiteSpace(candidate) || !System.IO.File.Exists(candidate))
                {
                    // If the decoded path points directly to an existing file, use it
                    if (System.IO.File.Exists(decoded)) candidate = decoded;
                    else
                    {
                        // Try case-insensitive match using filename portion
                        var filename = Path.GetFileName(decoded);
                        if (!string.IsNullOrWhiteSpace(filename))
                        {
                            var dirCandidate = Path.GetDirectoryName(candidate ?? string.Empty);
                            if (!string.IsNullOrWhiteSpace(dirCandidate) && Directory.Exists(dirCandidate))
                            {
                                var match = Directory.EnumerateFiles(dirCandidate).FirstOrDefault(f => string.Equals(Path.GetFileName(f), filename, StringComparison.OrdinalIgnoreCase));
                                if (!string.IsNullOrEmpty(match)) candidate = match;
                            }
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(candidate) || !System.IO.File.Exists(candidate))
                {
                    _logger.LogWarning("GetPdfByPath: File not found for decoded path: {Decoded}", decoded);
                    return NotFound();
                }

                var stream = new FileStream(candidate, FileMode.Open, FileAccess.Read, FileShare.Read);
                // Audit: pdf-by-path
                try
                {
                    var entry = new GIDataBackend.Models.AuditEntry
                    {
                        Action = "ViewMedia",
                        Entity = "PDF",
                        EntityId = Path.GetFileName(candidate),
                        Details = $"Served PDF by path for procedure {procedureId}",
                        IpAddress = Request.HttpContext.Connection.RemoteIpAddress?.ToString(),
                        UserAgent = Request.Headers["User-Agent"].ToString()
                    };
                    if (User?.Identity?.IsAuthenticated == true) { entry.Username = User.Identity.Name; var idc = User.Claims.FirstOrDefault(c => c.Type == System.Security.Claims.ClaimTypes.NameIdentifier)?.Value; if (int.TryParse(idc, out var uid)) entry.UserId = uid; }
                    await _audit.RecordAsync(entry);
                }
                catch { }

                return File(stream, "application/pdf", Path.GetFileName(candidate));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "GetPdfByPath: Error serving PDF by path for procedure {ProcedureId}", procedureId);
                return StatusCode(500, $"Error serving PDF by path: {ex.Message}");
            }
        }

    [HttpPost("health")]
        public IActionResult Health()
        {
            try
            {
                var basePath = _mediaSettings.BasePath;
                var basePathExists = Directory.Exists(basePath);

                return Ok(new
                {
                    status = "Media Controller is running",
                    timestamp = DateTime.UtcNow,
                    mediaBasePath = basePath,
                    basePathExists = basePathExists,
                    allowedImageExtensions = _mediaSettings.AllowedImageExtensions,
                    allowedVideoExtensions = _mediaSettings.AllowedVideoExtensions,
                    allowedPdfExtensions = _mediaSettings.AllowedPdfExtensions,
                    maxFileSize = _mediaSettings.MaxFileSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Media controller health check failed");
                return StatusCode(500, $"Media controller health check failed: {ex.Message}");
            }
        }

        [HttpPost("find-video-files")]
        public IActionResult FindVideoFiles([FromBody] VideoSearchRequest request)
        {
            try
            {
                if (string.IsNullOrEmpty(request.DatabasePath))
                {
                    return BadRequest("Database path is required");
                }

                // Clean the database path - remove UNC prefix and normalize
                string cleanPath = request.DatabasePath;
                if (cleanPath.StartsWith("\\\\MBENDOWAP001\\"))
                {
                    cleanPath = cleanPath.Substring("\\\\MBENDOWAP001\\".Length);
                }
                else if (cleanPath.StartsWith("//MBENDOWAP001/"))
                {
                    cleanPath = cleanPath.Substring("//MBENDOWAP001/".Length);
                }

                var localPath = ResolveLocalPath(cleanPath ?? string.Empty, forVideo: true);

                if (!Directory.Exists(localPath))
                {
                    return Ok(new
                    {
                        success = false,
                        message = $"Directory not found: {localPath}",
                        files = new List<VideoFileResult>()
                    });
                }

                var baseForVideos = !string.IsNullOrWhiteSpace(_mediaSettings.VideoBasePath) ? _mediaSettings.VideoBasePath : _mediaSettings.BasePath;

                var videoFiles = Directory.GetFiles(localPath)
                    .Where(f => _mediaSettings.AllowedVideoExtensions.Contains(Path.GetExtension(f).ToLower()))
                    .Select(f => new VideoFileResult
                    {
                        FileName = Path.GetFileName(f),
                        RelativePath = Path.GetRelativePath(baseForVideos, f).Replace("\\", "/"),
                        FullPath = f,
                        FileSize = new FileInfo(f).Length,
                        LastModified = new FileInfo(f).LastWriteTime,
                        Url = $"{Request.Scheme}://{Request.Host}/api/media/video/{Path.GetRelativePath(baseForVideos, f).Replace("\\", "/")}"
                    })
                    .ToList();

                return Ok(new
                {
                    success = true,
                    message = $"Found {videoFiles.Count} video files",
                    databasePath = request.DatabasePath,
                    localPath = localPath,
                    files = videoFiles
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error finding video files for path {DatabasePath}", request.DatabasePath);
                return StatusCode(500, $"Error finding video files: {ex.Message}");
            }
        }

        /// <summary>
        /// DEBUG: Resolve DB path and report candidate filesystem paths and file existence.
        /// GET: api/media/debug-resolve?procedureId=472010
        /// or GET: api/media/debug-resolve?path={encodedDbPath}
        /// </summary>
    [HttpPost("debug-resolve")]
    public async Task<IActionResult> DebugResolve([FromBody] GIDataBackend.DTOs.DebugResolveRequest request)
        {
            try
            {
        string? dbPath = request?.Path;
        object? reportInfo = null;

                var procedureId = request?.ProcedureId;
                if (procedureId.HasValue)
                {
                    var report = await _giDataService.GetReportByIdAsync(procedureId.Value);
                    if (report == null) return NotFound(new { error = "report not found" });
                    reportInfo = new
                    {
                        report.ProcedureID,
                        report.PDFDirectory,
                        report.PDFFileName,
                        report.ImageDirectory,
                        report.VideoDirectory,
                        report.MRN,
                        report.LastName,
                        report.ExamDate
                    };

                    if (string.IsNullOrWhiteSpace(dbPath)) dbPath = report.PDFDirectory ?? report.ImageDirectory ?? report.VideoDirectory;
                }

                if (string.IsNullOrWhiteSpace(dbPath)) return BadRequest(new { error = "path or procedureId is required" });

                var resolved = ResolveLocalPath(dbPath ?? string.Empty, forVideo: false);
                var exists = !string.IsNullOrWhiteSpace(resolved) && (System.IO.File.Exists(resolved) || Directory.Exists(resolved));

                var sampleFiles = new string[0];
                if (!string.IsNullOrWhiteSpace(resolved) && Directory.Exists(resolved))
                {
                    sampleFiles = Directory.EnumerateFiles(resolved).Take(25).Select(f => Path.GetFileName(f)).ToArray();
                }

                return Ok(new
                {
                    requestPath = dbPath,
                    resolved,
                    exists,
                    sampleFiles,
                    report = reportInfo,
                    mediaSettings = new {
                        basePath = _mediaSettings.BasePath,
                        imageBasePath = _mediaSettings.ImageBasePath,
                        videoBasePath = _mediaSettings.VideoBasePath
                    }
                });
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "DebugResolve failed");
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }

    public class VideoSearchRequest
    {
        public string DatabasePath { get; set; } = string.Empty;
    }

    public class VideoFileResult
    {
        public string FileName { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public DateTime LastModified { get; set; }
        public string Url { get; set; } = string.Empty;
    }
}