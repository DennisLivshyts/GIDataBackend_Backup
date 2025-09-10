using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Options;
using GIDataBackend.Configuration;
using GIDataBackend.Services;
using System.IO;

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

        public MediaController(
            IOptions<MediaSettings> mediaSettings,
            IGIDataService giDataService,
            ILogger<MediaController> logger)
        {
            _mediaSettings = mediaSettings.Value;
            _giDataService = giDataService;
            _logger = logger;
            _contentTypeProvider = new FileExtensionContentTypeProvider();
        }

        [HttpGet("serve-video")]
        public async Task<IActionResult> ServeVideo([FromQuery] string path)
        {
            try
            {
                _logger.LogInformation("ServeVideo called with path: {Path}", path);
                
                var fullPath = Path.Combine(_mediaSettings.BasePath, path.Replace('/', '\\'));
                
                // If the exact file doesn't exist, try different video formats
                if (!System.IO.File.Exists(fullPath))
                {
                    var directory = Path.GetDirectoryName(fullPath);
                    var fileNameWithoutExt = Path.GetFileNameWithoutExtension(fullPath);
                    var extensions = new[] { ".mp4", ".avi", ".mov", ".wmv" };
                    
                    foreach (var ext in extensions)
                    {
                        var altPath = Path.Combine(directory, fileNameWithoutExt + ext);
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
                
                // Determine content type based on file extension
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

        /// <summary>
        /// Get a specific image file for a procedure
        /// </summary>
        [HttpGet("image/{procedureId}/{fileName}")]
        public async Task<IActionResult> GetImage(int procedureId, string fileName)
        {
            try
            {
                var report = await _giDataService.GetReportByIdAsync(procedureId);
                if (report?.ImageDirectory == null)
                {
                    return NotFound($"No image directory found for procedure {procedureId}");
                }

                var fullPath = Path.Combine(_mediaSettings.BasePath, report.ImageDirectory, fileName);
                
                if (!System.IO.File.Exists(fullPath))
                {
                    return NotFound($"Image not found: {fileName}");
                }

                // Validate file extension
                var extension = Path.GetExtension(fullPath).ToLower();
                if (!_mediaSettings.AllowedImageExtensions.Contains(extension))
                {
                    return BadRequest($"File type {extension} is not allowed");
                }

                var fileBytes = await System.IO.File.ReadAllBytesAsync(fullPath);
                
                if (_contentTypeProvider.TryGetContentType(fullPath, out var contentType))
                {
                    return File(fileBytes, contentType);
                }

                return File(fileBytes, "application/octet-stream");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error serving image {FileName} for procedure {ProcedureId}", fileName, procedureId);
                return StatusCode(500, $"Error serving image: {ex.Message}");
            }
        }

        // Backward compatibility - original image endpoint
        [HttpGet("image/{**filePath}")]
        public async Task<IActionResult> GetImageLegacy(string filePath)
        {
            try
            {
                var fullPath = Path.Combine(_mediaSettings.BasePath, filePath.Replace("/", "\\"));
                
                if (!System.IO.File.Exists(fullPath))
                {
                    return NotFound($"Image not found: {filePath}");
                }

                var fileBytes = await System.IO.File.ReadAllBytesAsync(fullPath);
                
                if (_contentTypeProvider.TryGetContentType(fullPath, out var contentType))
                {
                    return File(fileBytes, contentType);
                }

                return File(fileBytes, "application/octet-stream");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error serving legacy image {FilePath}", filePath);
                return StatusCode(500, $"Error serving image: {ex.Message}");
            }
        }

        [HttpGet("video/{**filePath}")]
        public IActionResult GetVideoLegacy(string filePath)
        {
            try
            {
                var fullPath = Path.Combine(_mediaSettings.BasePath, filePath.Replace("/", "\\"));
                
                if (!System.IO.File.Exists(fullPath))
                {
                    // Try to find the file with different extensions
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

                        // If still not found, try any video file in the directory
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

        [HttpGet("health")]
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

                var localPath = Path.Combine(_mediaSettings.BasePath, cleanPath.Replace("/", "\\"));

                if (!Directory.Exists(localPath))
                {
                    return Ok(new { 
                        success = false, 
                        message = $"Directory not found: {localPath}",
                        files = new List<VideoFileResult>()
                    });
                }

                var videoFiles = Directory.GetFiles(localPath)
                    .Where(f => _mediaSettings.AllowedVideoExtensions.Contains(Path.GetExtension(f).ToLower()))
                    .Select(f => new VideoFileResult
                    {
                        FileName = Path.GetFileName(f),
                        RelativePath = Path.GetRelativePath(_mediaSettings.BasePath, f).Replace("\\", "/"),
                        FullPath = f,
                        FileSize = new FileInfo(f).Length,
                        LastModified = new FileInfo(f).LastWriteTime,
                        Url = $"{Request.Scheme}://{Request.Host}/api/media/video/{Path.GetRelativePath(_mediaSettings.BasePath, f).Replace("\\", "/")}"
                    })
                    .ToList();

                return Ok(new { 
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
