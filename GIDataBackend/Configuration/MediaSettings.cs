namespace GIDataBackend.Configuration
{
    public class MediaSettings
    {
        public string BasePath { get; set; } = string.Empty;        // existing fallback
        public string ImageBasePath { get; set; } = string.Empty;   // add this
        public string VideoBasePath { get; set; } = string.Empty;   // add this
        public string[] AllowedImageExtensions { get; set; } = Array.Empty<string>();
        public string[] AllowedVideoExtensions { get; set; } = Array.Empty<string>();
        public string[] AllowedPdfExtensions { get; set; } = Array.Empty<string>();
        public long MaxFileSize { get; set; } = 100 * 1024 * 1024; // 100MB default
    }
}
