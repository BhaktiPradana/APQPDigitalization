using APQPDashboard.Services.Configuration;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;
namespace APQPDashboard.Services
{
    public class EmailService : IEmailService
    {
        private readonly SmtpSettings _smtpSettings;
        private readonly ILogger<EmailService> _logger;
        public EmailService(IOptions<SmtpSettings> smtpSettings, ILogger<EmailService> logger)
        {
            _smtpSettings = smtpSettings.Value;
            _logger = logger;
        }
        public async Task SendEmailAsync(
            IEnumerable<string> to,
            string subject,
            string body,
            IEnumerable<string>? cc = null,
            IEnumerable<string>? bcc = null)
        {
            var validToAddresses = to.Where(email => !string.IsNullOrWhiteSpace(email)).ToList();
            if (!validToAddresses.Any())
            {
                _logger.LogWarning("Email not sent. 'To' address list is empty or invalid.");
                return;
            }
            try
            {
                var from = new MailAddress(_smtpSettings.FromAddress, _smtpSettings.FromName);
                var message = new MailMessage
                {
                    From = from,
                    Subject = subject,
                    Body = body,
                    IsBodyHtml = true
                };
                foreach (var email in validToAddresses) { message.To.Add(email); }
                if (cc != null)
                {
                    foreach (var email in cc.Where(e => !string.IsNullOrWhiteSpace(e))) { message.CC.Add(email); }
                }
                if (bcc != null)
                {
                    foreach (var email in bcc.Where(e => !string.IsNullOrWhiteSpace(e))) { message.Bcc.Add(email); }
                }
                if (!string.IsNullOrEmpty(_smtpSettings.BccAddress))
                {
                    message.Bcc.Add(_smtpSettings.BccAddress);
                }
                using var client = new SmtpClient(_smtpSettings.Server, _smtpSettings.Port)
                {
                    Credentials = !string.IsNullOrEmpty(_smtpSettings.Username)
                                ? new NetworkCredential(_smtpSettings.Username, _smtpSettings.Password)
                                : null,
                    EnableSsl = _smtpSettings.EnableSsl
                };
                await client.SendMailAsync(message);
                _logger.LogInformation("Email sent successfully to: {To}", string.Join(", ", validToAddresses));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email. To: {To}, Subject: {Subject}", string.Join(", ", validToAddresses), subject);
            }
        }
    }
}
