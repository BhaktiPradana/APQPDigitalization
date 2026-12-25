namespace APQPDashboard.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(
            IEnumerable<string> to,
            string subject,
            string body,
            IEnumerable<string>? cc = null,
            IEnumerable<string>? bcc = null);
    }
}
