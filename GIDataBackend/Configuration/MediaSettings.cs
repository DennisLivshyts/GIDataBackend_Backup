namespace GIDataBackend.Configuration
{
    public class MediaSettings
    {
        public string BasePath { get; set; } = string.Empty;
        public string[] AllowedImageExtensions { get; set; } = Array.Empty<string>();
        public string[] AllowedVideoExtensions { get; set; } = Array.Empty<string>();
        public string[] AllowedPdfExtensions { get; set; } = Array.Empty<string>();
        public long MaxFileSize { get; set; } = 100 * 1024 * 1024; // 100MB default
    }
}
