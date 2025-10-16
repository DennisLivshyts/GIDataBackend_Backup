namespace GIDataBackend.Configuration
{
    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 25;
        public bool UseSsl { get; set; } = true;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromName { get; set; } = "GI Data Portal";
        public string FromEmail { get; set; } = string.Empty;
        public string SupportEmail { get; set; } = "GISupportGroup@ucsf.edu";
        // Optional path (directory) where SMTP protocol logs will be written. If empty, protocol logging is disabled.
        public string? ProtocolLogPath { get; set; }
    }
}
