namespace TaskManagementSystem.BLL.Interfaces;

// The BLL only knows "send this email". The real implementation lives in the PL
// (a logging fake for development; swap it for SMTP / SendGrid / Azure Communication Services later).
// Forgot password can reuse the same interface.
public interface IEmailService
{
    Task SendAsync(string toEmail, string subject, string body);
}
