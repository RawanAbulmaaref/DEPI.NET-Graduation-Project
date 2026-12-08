using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;
using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Services
{
    // Values come from the "Smtp" section of the configuration (use user-secrets, never commit the password)
    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool EnableSsl { get; set; } = true;
        public string User { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = "TaskFlow";
    }

    // Sends the email through a real SMTP server (Gmail, Mailtrap, SendGrid...).
    // Program.cs uses it only when Smtp:Host is configured; otherwise LoggingEmailService is used.
    public class SmtpEmailService : IEmailService
    {
        private readonly SmtpSettings _settings;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IOptions<SmtpSettings> options, ILogger<SmtpEmailService> logger)
        {
            _settings = options.Value;
            _logger = logger;
        }

        public async Task SendAsync(string toEmail, string subject, string body)
        {
            var from = string.IsNullOrWhiteSpace(_settings.FromEmail) ? _settings.User : _settings.FromEmail;

            using var message = new MailMessage
            {
                From = new MailAddress(from, _settings.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = false
            };
            message.To.Add(toEmail);

            using var client = new SmtpClient(_settings.Host, _settings.Port)
            {
                EnableSsl = _settings.EnableSsl,
                Credentials = new NetworkCredential(_settings.User, _settings.Password)
            };

            try
            {
                await client.SendMailAsync(message);
                _logger.LogInformation("Email sent to {To}: {Subject}", toEmail, subject);
            }
            catch (Exception ex)
            {
                // The callers (register, resend, invitations) already handle a failed send
                _logger.LogError(ex, "Failed to send email to {To}", toEmail);
                throw;
            }
        }
    }
}
