using GIDataBackend.Configuration;
using GIDataBackend.Data;
using GIDataBackend.DTOs;
using GIDataBackend.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace GIDataBackend.Services
{
    public class AccountRequestService : IAccountRequestService
    {
        private readonly SmtpSettings _smtp;
        private readonly ILogger<AccountRequestService> _logger;

        public AccountRequestService(IOptions<SmtpSettings> smtpOptions, ILogger<AccountRequestService> logger)
        {
            _smtp = smtpOptions.Value;
            _logger = logger;
        }

        public async Task SendRequestAsync(AccountRequestDto dto)
        {
            try
            {
                var msg = new MimeMessage();
                // Prefer using the requestor's email as the From header so support sees who requested the account.
                // Fallback to configured FromEmail when the provided email is missing or invalid.
                string fromAddress = !string.IsNullOrWhiteSpace(dto.Email) ? dto.Email : _smtp.FromEmail;
                string fromName = (!string.IsNullOrWhiteSpace(dto.FirstName) || !string.IsNullOrWhiteSpace(dto.LastName))
                    ? $"{dto.FirstName} {dto.LastName}".Trim()
                    : _smtp.FromName;
                try
                {
                    msg.From.Add(new MailboxAddress(fromName, fromAddress));
                }
                catch
                {
                    // If the provided email is not a valid mailbox, fall back to configured FromEmail
                    msg.From.Add(new MailboxAddress(_smtp.FromName, _smtp.FromEmail));
                }
                // Ensure replies go to the requestor for convenience
                try {
                    if (!string.IsNullOrWhiteSpace(dto.Email)) msg.ReplyTo.Add(MailboxAddress.Parse(dto.Email));
                } catch { /* ignore invalid reply-to */ }
                msg.To.Add(MailboxAddress.Parse(_smtp.SupportEmail));
                msg.Subject = $"New Account Request: {dto.FirstName} {dto.LastName} ({dto.NetworkLogin})";

                var builder = new BodyBuilder();
                builder.HtmlBody = $@"
                    <h3>New Account Request for GI Data Portal</h3>
                    <table border='1' cellpadding='4' cellspacing='0'>
                      <tr><td><strong>First Name</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.FirstName)}</td></tr>
                      <tr><td><strong>Last Name</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.LastName)}</td></tr>
                      <tr><td><strong>Network Login</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.NetworkLogin)}</td></tr>
                      <tr><td><strong>Email</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.Email)}</td></tr>
                      <tr><td><strong>Title</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.Title)}</td></tr>
                      <tr><td><strong>Group</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.Group)}</td></tr>
                      <tr><td><strong>Role</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.Role)}</td></tr>
                      <tr><td><strong>Manager Name</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.ManagerName)}</td></tr>
                      <tr><td><strong>Manager Email</strong></td><td>{System.Net.WebUtility.HtmlEncode(dto.ManagerEmail)}</td></tr>
                    </table>
                ";

                builder.TextBody = $"New Account Request:\n\nFirst Name: {dto.FirstName}\nLast Name: {dto.LastName}\nNetwork Login: {dto.NetworkLogin}\nEmail: {dto.Email}\nTitle: {dto.Title}\nGroup: {dto.Group}\nRole: {dto.Role}\nManager Name: {dto.ManagerName}\nManager Email: {dto.ManagerEmail}";

                msg.Body = builder.ToMessageBody();

                // Prepare protocol logging if configured
                string? logFilePath = null;
                if (!string.IsNullOrWhiteSpace(_smtp.ProtocolLogPath))
                {
                    try
                    {
                        // Ensure directory exists
                        var dir = _smtp.ProtocolLogPath!;
                        System.IO.Directory.CreateDirectory(dir);
                        var ts = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
                        var fname = $"smtp_{ts}_{Guid.NewGuid().ToString().Substring(0,8)}.log";
                        logFilePath = System.IO.Path.Combine(dir, fname);
                    }
                    catch (Exception ex)
                    {
                        // If protocol log path can't be prepared, log and continue without logging
                        _logger.LogWarning(ex, "Failed to prepare SMTP protocol log path '{Path}', continuing without protocol logging", _smtp.ProtocolLogPath);
                        logFilePath = null;
                    }
                }

                // Use ProtocolLogger when logFilePath is set
                if (!string.IsNullOrWhiteSpace(logFilePath))
                {
                    using var protocolLogger = new MailKit.ProtocolLogger(logFilePath);
                    using var smtp = new SmtpClient(protocolLogger);
                    var secure = _smtp.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
                    await smtp.ConnectAsync(_smtp.Host, _smtp.Port, secure);
                    if (!string.IsNullOrWhiteSpace(_smtp.Username))
                    {
                        await smtp.AuthenticateAsync(_smtp.Username, _smtp.Password);
                    }
                    await smtp.SendAsync(msg);
                    await smtp.DisconnectAsync(true);
                    _logger.LogInformation("Account request email sent for {NetworkLogin}. SMTP protocol log: {Log}", dto.NetworkLogin, logFilePath);
                }
                else
                {
                    using var smtp = new SmtpClient();
                    var secure = _smtp.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
                    await smtp.ConnectAsync(_smtp.Host, _smtp.Port, secure);
                    if (!string.IsNullOrWhiteSpace(_smtp.Username))
                    {
                        await smtp.AuthenticateAsync(_smtp.Username, _smtp.Password);
                    }
                    await smtp.SendAsync(msg);
                    await smtp.DisconnectAsync(true);
                    _logger.LogInformation("Account request email sent for {NetworkLogin}", dto.NetworkLogin);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send account request email for {NetworkLogin}", dto.NetworkLogin);
                throw;
            }
        }
    }
}
