using APQPDashboard.Data;
using APQPDashboard.Services;
using Microsoft.EntityFrameworkCore;
using System.Text;
namespace APQPDashboard.Services
{
    public class ApprovalReminderService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ApprovalReminderService> _logger;
        private readonly TimeZoneInfo _localTimeZone;
        private DateOnly _lastReminderSentDate;
        public ApprovalReminderService(IServiceProvider serviceProvider, ILogger<ApprovalReminderService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            try
            {
                _localTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                _logger.LogWarning("Time zone 'SE Asia Standard Time' not found. Falling back to UTC+7.");
                _localTimeZone = TimeZoneInfo.CreateCustomTimeZone("WIB", TimeSpan.FromHours(7), "WIB", "WIB");
            }
            _lastReminderSentDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _localTimeZone).AddDays(-1));
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Approval Reminder Service is starting.");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndSendDailyReminders(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred in Approval Reminder Service execution loop.");
                }
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
            _logger.LogInformation("Approval Reminder Service is stopping.");
        }
        private async Task CheckAndSendDailyReminders(CancellationToken stoppingToken)
        {
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _localTimeZone);
            var currentDate = DateOnly.FromDateTime(localNow);
            var reminderTime = new TimeOnly(10, 0);
            if (localNow.Hour == reminderTime.Hour && currentDate > _lastReminderSentDate)
            {
                _lastReminderSentDate = currentDate;
                _logger.LogInformation("Executing daily reminders at {Time}", localNow);
                using var scope = _serviceProvider.CreateScope();
                var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
                var appBaseUrl = config.GetValue<string>("ApplicationSettings:BaseUrl") ?? "https://localhost:5001";
                try
                {
                    await SendManagerApprovalReminders(scope, stoppingToken, appBaseUrl, localNow);
                    await SendStaffTaskReminders(scope, stoppingToken, appBaseUrl, localNow);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "A critical error occurred during the daily reminder execution batch.");
                }
            }
        }
        private async Task SendManagerApprovalReminders(IServiceScope scope, CancellationToken stoppingToken, string appBaseUrl, DateTime localNow)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
            _logger.LogInformation("Running check for Manager Approval Reminders...");
            var pendingApprovals = await dbContext.ApprovalRequests
                .Where(ar => ar.Status == "Pending")
                .Include(ar => ar.RequestorUser)
                .Include(ar => ar.ApproverUser)
                .Include(ar => ar.Section)
                    .ThenInclude(s => s.Project)
                        .ThenInclude(p => p.Customer)
                .ToListAsync(stoppingToken);
            if (!pendingApprovals.Any())
            {
                _logger.LogInformation("No pending approvals found. Skipping manager reminders.");
                return;
            }
            var groupedByApprover = pendingApprovals.GroupBy(ar => ar.ApproverUser);
            foreach (var group in groupedByApprover)
            {
                if (stoppingToken.IsCancellationRequested) break;
                var approver = group.Key;
                var requests = group.ToList();
                var ccEmails = requests.Select(r => r.RequestorUser.Email)
                                       .Where(e => !string.IsNullOrEmpty(e))
                                       .Distinct()
                                       .ToList();
                if (approver == null || string.IsNullOrEmpty(approver.Email))
                {
                    _logger.LogWarning("Skipping reminder for {Count} requests, approver user or email is invalid.", requests.Count);
                    continue;
                }
                try
                {
                    var subject = $"[DAILY REMINDER] You have {requests.Count} APQP request(s) awaiting approval";
                    var bodyBuilder = new StringBuilder();
                    bodyBuilder.AppendLine($"<h3>Hello {approver.Fullname},</h3>");
                    bodyBuilder.AppendLine($"<p>This is a daily reminder that you have <b>{requests.Count} request(s)</b> waiting for your approval. Please review them at your earliest convenience.</p>");
                    bodyBuilder.AppendLine("<h4>Pending Requests Summary:</h4>");
                    bodyBuilder.AppendLine("<table border='1' cellpadding='5' style='border-collapse: collapse; width: 100%; font-family: sans-serif;'>");
                    bodyBuilder.AppendLine("<tr style='background-color: #f2f2f2; text-align: left;'><th>Project</th><th>Phase</th><th>Section</th><th>Requested By</th><th>Request Date</th></tr>");
                    foreach (var req in requests)
                    {
                        bodyBuilder.AppendLine($"<tr>");
                        bodyBuilder.AppendLine($"<td>{req.Section.Project?.Description ?? "N/A"} ({req.Section.Project?.OSIE_PN ?? "N/A"})</td>");
                        bodyBuilder.AppendLine($"<td>{req.Section.PhaseName}</td>");
                        bodyBuilder.AppendLine($"<td>{req.Section.SectionName}</td>");
                        bodyBuilder.AppendLine($"<td>{req.RequestorUser?.Fullname ?? "N/A"}</td>");
                        bodyBuilder.AppendLine($"<td>{req.Timestamp.ToLocalTime():dd-MMM-yyyy}</td>");
                        bodyBuilder.AppendLine($"</tr>");
                    }
                    bodyBuilder.AppendLine("</table>");
                    bodyBuilder.AppendLine($"<p style='margin-top: 20px;'>Please log in to your dashboard to review:</p>");
                    bodyBuilder.AppendLine($"<a href='{appBaseUrl}/Manager/Index' style='display: inline-block; padding: 10px 15px; background-color: #007bff; color: white; text-decoration: none; border-radius: 5px;'>Login to Dashboard</a>");
                    await emailService.SendEmailAsync(
                        to: new List<string> { approver.Email },
                        subject: subject,
                        body: bodyBuilder.ToString(),
                        cc: ccEmails
                    );
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send daily reminder email to {Email}", approver.Email);
                }
            }
            _logger.LogInformation("Sent daily approval reminders for {Count} pending approvals.", pendingApprovals.Count);
        }
        private async Task SendStaffTaskReminders(IServiceScope scope, CancellationToken stoppingToken, string appBaseUrl, DateTime localNow)
        {
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
            _logger.LogInformation("Running check for Staff Open Task Reminders...");
            var today = DateOnly.FromDateTime(localNow);
            var openTasks = await dbContext.APQPSections
                .Where(s => s.TaskStatus == "Open")
                .Include(s => s.Project)
                    .ThenInclude(p => p.Customer)
                .ToListAsync(stoppingToken);
            if (!openTasks.Any())
            {
                _logger.LogInformation("No open tasks found. Skipping staff reminders.");
                return;
            }
            var groupedByStaffId = openTasks
                .Where(s => s.Project != null && s.Project.CreatedByUserId != 0)
                .GroupBy(s => s.Project.CreatedByUserId);
            foreach (var group in groupedByStaffId)
            {
                if (stoppingToken.IsCancellationRequested) break;
                var staffUserId = group.Key;
                var tasks = group.ToList();
                var staffUser = await dbContext.Users.FindAsync(new object[] { staffUserId }, cancellationToken: stoppingToken);
                if (staffUser == null || string.IsNullOrEmpty(staffUser.Email))
                {
                    _logger.LogWarning("Skipping task reminder for UserId {UserId}, user not found or email is invalid.", staffUserId);
                    continue;
                }
                try
                {
                    var subject = $"[DAILY REMINDER] You have {tasks.Count} open task(s) in APQP";
                    var bodyBuilder = new StringBuilder();
                    bodyBuilder.AppendLine($"<h3>Hello {staffUser.Fullname},</h3>");
                    bodyBuilder.AppendLine($"<p>This is a daily reminder that you have <b>{tasks.Count} open task(s)</b> in the APQP system. Please update them at your earliest convenience.</p>");
                    bodyBuilder.AppendLine("<h4>Open Tasks Summary:</h4>");
                    bodyBuilder.AppendLine("<table border='1' cellpadding='5' style='border-collapse: collapse; width: 100%; font-family: sans-serif;'>");
                    bodyBuilder.AppendLine("<tr style='background-color: #f2f2f2; text-align: left;'><th>Project</th><th>Phase</th><th>Task</th><th>Due Date</th><th>Status</th></tr>");
                    foreach (var task in tasks.OrderBy(t => t.Project.OSIE_PN).ThenBy(t => t.PhaseName).ThenBy(t => t.DueDate))
                    {
                        string dueDateString = task.DueDate.HasValue ? task.DueDate.Value.ToString("dd-MMM-yyyy") : "N/A";
                        string statusStyle = "";
                        if (task.DueDate.HasValue && DateOnly.FromDateTime(task.DueDate.Value) < today)
                        {
                            statusStyle = "style='color: red; font-weight: bold;'";
                            dueDateString = $"{dueDateString} (OVERDUE)";
                        }
                        bodyBuilder.AppendLine($"<tr {statusStyle}>");
                        bodyBuilder.AppendLine($"<td>{task.Project?.Description ?? "N/A"} ({task.Project?.OSIE_PN ?? "N/A"})</td>");
                        bodyBuilder.AppendLine($"<td>{task.PhaseName}</td>");
                        bodyBuilder.AppendLine($"<td>{task.SectionName}</td>");
                        bodyBuilder.AppendLine($"<td>{dueDateString}</td>");
                        bodyBuilder.AppendLine($"<td>{task.TaskStatus}</td>");
                        bodyBuilder.AppendLine($"</tr>");
                    }
                    bodyBuilder.AppendLine("</table>");
                    bodyBuilder.AppendLine($"<p style='margin-top: 20px;'>Please log in to your dashboard to review:</p>");
                    bodyBuilder.AppendLine($"<a href='{appBaseUrl}' style='display: inline-block; padding: 10px 15px; background-color: #007bff; color: white; text-decoration: none; border-radius: 5px;'>Login to Dashboard</a>");
                    await emailService.SendEmailAsync(
                        to: new List<string> { staffUser.Email },
                        subject: subject,
                        body: bodyBuilder.ToString()
                    );
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send daily task reminder email to {Email}", staffUser.Email);
                }
            }
            _logger.LogInformation("Sent daily task reminders for {Count} open tasks.", openTasks.Count);
        }
    }
}
