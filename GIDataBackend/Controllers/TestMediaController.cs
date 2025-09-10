using Microsoft.AspNetCore.Mvc;

namespace GIDataBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TestMediaController : ControllerBase
    {
        [HttpGet("debug-report/{id}")]
        public IActionResult DebugReport(int id)
        {
            // This will help us debug what values are actually in the database
            // You can integrate this with your existing service to get a real report
            return Ok(new 
            { 
                message = "Debug endpoint created",
                mediaBasePath = @"\\MBENDOWAP001\",
                suggestion = "Use this to check actual database values for imageFound/videoFound fields"
            });
        }

        [HttpGet("test-file-access")]
        public IActionResult TestFileAccess()
        {
            try
            {
                var testPath = @"\\MBENDOWAP001\";
                var exists = System.IO.Directory.Exists(testPath);
                
                return Ok(new 
                { 
                    path = testPath,
                    accessible = exists,
                    message = exists ? "UNC path is accessible" : "UNC path is NOT accessible"
                });
            }
            catch (Exception ex)
            {
                return Ok(new 
                { 
                    error = ex.Message,
                    message = "Error accessing UNC path"
                });
            }
        }
    }
}
