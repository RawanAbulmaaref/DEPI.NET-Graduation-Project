using TaskManagementSystem.BLL.Interfaces;

namespace TaskMangementSystem.PL.Services
{
    // Development stand-in: it does not send anything, it writes the email to the console / output window.
    // Open the invitation link from the log to test accepting. Replace with a real SMTP implementation before deploying.
    public class LoggingEmailService : IEmailService
    {
        private readonly ILogger<LoggingEmailService> _logger;

        public LoggingEmailService(ILogger<LoggingEmailService> logger)
        {
            _logger = logger;
        }

        public Task SendAsync(string toEmail, string subject, string body)
        {
            _logger.LogInformation("EMAIL to {To}\nSubject: {Subject}\n{Body}", toEmail, subject, body);
            return Task.CompletedTask;
        }
    }
}
