using APQPDashboard.Data;
using APQPDashboard.Models;
using APQPDashboard.Services;
using APQPDashboard.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
namespace APQPDashboard.Controllers
{
    [Authorize(Roles = "Manager")]
    public class ManagerController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IFtpService _ftpService;
        private readonly ILogger<ManagerController> _logger;
        private readonly IEmailService _emailService;
        private readonly string _baseUrl;
        public ManagerController(AppDbContext context, IFtpService ftpService, ILogger<ManagerController> logger, IEmailService emailService, IConfiguration configuration)
        {
            _context = context;
            _ftpService = ftpService;
            _logger = logger;
            _emailService = emailService;
            _baseUrl = configuration.GetValue<string>("ApplicationSettings:BaseUrl") ?? "https://localhost:5001";
        }
        public async Task<IActionResult> Index()
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var currentManagerId) || currentManagerId == 0)
            {
                return Unauthorized("User ID not found or invalid.");
            }
            var user = await _context.Users.Include(u => u.Department).FirstOrDefaultAsync(u => u.UserId == currentManagerId);
            bool isProgramManager = user?.Department?.DepartmentName == "Program";
            var viewModel = new ManagerDashboardViewModel();
            if (isProgramManager)
            {
                var allPendingApprovals = await _context.ApprovalRequests
                    .Where(ar => ar.ApproverUserId == currentManagerId && ar.Status == "Pending")
                    .Include(ar => ar.Section.Project.Customer)
                    .Include(ar => ar.RequestorUser)
                    .ToListAsync();
                viewModel.Phase1Approvals = allPendingApprovals.Where(ar => ar.Section?.PhaseName == "Phase 1 (Plan and Define)").ToList();
                viewModel.Phase2Approvals = allPendingApprovals.Where(ar => ar.Section?.PhaseName == "Phase 2 (Process Design & Dev)").ToList();
                viewModel.Phase3Approvals = allPendingApprovals.Where(ar => ar.Section?.PhaseName == "Phase 3 (Process Validation)").ToList();
            }
            var query = _context.PhaseApprovals
                .Include(pa => pa.Project)
                    .ThenInclude(p => p.Customer)
                .Where(pa =>
                    pa.ApproverUserId == currentManagerId &&
                    pa.ApprovalDate == null
                )
                .Where(pa =>
                    (pa.PhaseName == "Phase 1 (Plan and Define)" && pa.Project.IsPhase1ReleasedToAll) ||
                    (pa.PhaseName == "Phase 2 (Process D and D)" && pa.Project.IsPhase2ReleasedToAll) ||
                    (pa.PhaseName == "Phase 3 (Process Validation)" && pa.Project.IsPhase3ReleasedToAll)
                );
            var resultsFromDb = await query.ToListAsync();
            var signOffTargets = resultsFromDb
                .Select(pa => new SignOffTarget
                {
                    ProjectId = pa.ProjectId,
                    PhaseName = pa.PhaseName,
                    DisplayName = $"{pa.Project.Description} ({pa.Project.OSIE_PN}) - {pa.PhaseName.Substring(0, 7)}"
                })
                .OrderBy(t => t.DisplayName)
                .ToList();
            viewModel.SignOffTargets = signOffTargets;
            return View(viewModel);
        }
        [HttpPost]
        public async Task<IActionResult> Approve(int approvalId)
        {
            try
            {
                var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdString, out var currentManagerId) || currentManagerId == 0)
                {
                    return Unauthorized("User ID not found or invalid.");
                }
                var approval = await _context.ApprovalRequests.FindAsync(approvalId);
                if (approval == null) return NotFound();
                if (approval.ApproverUserId != currentManagerId) return Unauthorized();
                approval.Status = "Approved";
                approval.ApproverComments = "Approved";
                _context.ApprovalRequests.Update(approval);
                var otherPendingRequests = await _context.ApprovalRequests
              .Where(ar => ar.SectionId == approval.SectionId &&
                    ar.ApprovalId != approvalId &&
                                ar.Status == "Pending")
              .ToListAsync();
                if (otherPendingRequests.Any())
                {
                    _context.ApprovalRequests.RemoveRange(otherPendingRequests);
                }
                await _context.SaveChangesAsync();
                await CheckAndUpdateParentStatus(approval.SectionId);
                TempData["SuccessMessage"] = "Section berhasil di-approve.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Gagal approve: {ex.Message}";
            }
            return RedirectToAction("Index");
        }
        [HttpPost]
        public async Task<IActionResult> ApproveSelected(List<int> approvalIds)
        {
            if (approvalIds == null || !approvalIds.Any())
            {
                TempData["ErrorMessage"] = "Tidak ada item yang dipilih untuk di-approve.";
                return RedirectToAction("Index");
            }
            try
            {
                var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdString, out var currentManagerId) || currentManagerId == 0)
                {
                    return Unauthorized("User ID not found or invalid.");
                }
                var sectionIdsToUpdate = new HashSet<int>();
                var approvalsToUpdate = new List<ApprovalRequest>();
                var validApprovals = await _context.ApprovalRequests
              .Where(ar => approvalIds.Contains(ar.ApprovalId) &&
                    ar.ApproverUserId == currentManagerId &&
                    ar.Status == "Pending")
              .ToListAsync();
                foreach (var approval in validApprovals)
                {
                    approval.Status = "Approved";
                    approval.ApproverComments = "Approved";
                    approvalsToUpdate.Add(approval);
                    sectionIdsToUpdate.Add(approval.SectionId);
                }
                if (approvalsToUpdate.Any())
                {
                    _context.ApprovalRequests.UpdateRange(approvalsToUpdate);
                }
                if (sectionIdsToUpdate.Any())
                {
                    var otherPendingRequests = await _context.ApprovalRequests
                      .Where(ar => sectionIdsToUpdate.Contains(ar.SectionId) &&
                                          ar.Status == "Pending" &&
                            !approvalIds.Contains(ar.ApprovalId))
                              .ToListAsync();
                    if (otherPendingRequests.Any())
                    {
                        _context.ApprovalRequests.RemoveRange(otherPendingRequests);
                    }
                }
                await _context.SaveChangesAsync();
                foreach (var sectionId in sectionIdsToUpdate)
                {
                    await CheckAndUpdateParentStatus(sectionId);
                }
                TempData["SuccessMessage"] = $"{approvalsToUpdate.Count} section berhasil di-approve.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Gagal approve: {ex.Message}";
            }
            return RedirectToAction("Index");
        }
        [HttpPost]
        public async Task<IActionResult> Reject(int approvalId, string comments)
        {
            try
            {
                var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdString, out var currentManagerId) || currentManagerId == 0)
                {
                    return Unauthorized("User ID not found or invalid.");
                }
                var approval = await _context.ApprovalRequests
                                       .Include(ar => ar.Section)
                                            .ThenInclude(s => s.Project)
                                       .Include(ar => ar.RequestorUser)
                                       .FirstOrDefaultAsync(ar => ar.ApprovalId == approvalId);
                if (approval == null) return NotFound();
                if (approval.ApproverUserId != currentManagerId) return Unauthorized();
                approval.Status = "Rejected";
                approval.ApproverComments = comments;
                _context.ApprovalRequests.Update(approval);
                var section = approval.Section;
                if (section != null)
                {
                    section.Status = "Rejected";
                    section.TaskStatus = "Open";
                    section.RejectionComments = comments;
                    _context.APQPSections.Update(section);
                    var project = section.Project;
                    if (project != null)
                    {
                        if (section.PhaseName.Contains("Phase 1")) project.Phase1_Status = "On Progress";
                        if (section.PhaseName.Contains("Phase 2")) project.Phase2_Status = "On Progress";
                        if (section.PhaseName.Contains("Phase 3")) project.Phase3_Status = "On Progress";
                        _context.APQPProjects.Update(project);
                    }
                }
                var otherPendingRequests = await _context.ApprovalRequests
                    .Where(ar => ar.SectionId == approval.SectionId && ar.Status == "Pending")
                    .ToListAsync();
                if (otherPendingRequests.Any())
                {
                    _context.ApprovalRequests.RemoveRange(otherPendingRequests);
                }
                await _context.SaveChangesAsync();
                try
                {
                    var requestor = approval.RequestorUser;
                    var manager = await _context.Users.FindAsync(currentManagerId);
                    if (requestor != null && !string.IsNullOrEmpty(requestor.Email))
                    {
                        var subject = $"[APQP REJECTED] Action Required: {approval.Section.Project.Description} - {approval.Section.PhaseName}";
                        var body = new StringBuilder();
                        body.AppendLine($"<h3>Hello {requestor.Fullname},</h3>");
                        body.AppendLine($"<p>Your submission for <b>{approval.Section.SectionName}</b> in <b>{approval.Section.PhaseName}</b> has been <b>REJECTED</b> by {manager?.Fullname}.</p>");
                        body.AppendLine($"<p><b>Comments:</b> {comments}</p>");
                        body.AppendLine($"<p>Please fix and re-submit.</p>");
                        await _emailService.SendEmailAsync(new List<string> { requestor.Email }, subject, body.ToString());
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send email");
                }
                TempData["SuccessMessage"] = "Section berhasil di-reject.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"Gagal reject: {ex.Message}";
            }
            return RedirectToAction("Index");
        }
        private async Task CheckAndUpdateParentStatus(int sectionId)
        {
            var allApprovalsForSection = await _context.ApprovalRequests
              .Where(ar => ar.SectionId == sectionId)
              .ToListAsync();
            bool anyPending = allApprovalsForSection.Any(ar => ar.Status == "Pending");
            bool anyApproved = allApprovalsForSection.Any(ar => ar.Status == "Approved");
            bool isSectionComplete = anyApproved && !anyPending;
            if (!isSectionComplete) return;
            var section = await _context.APQPSections.FindAsync(sectionId);
            if (section == null) return;
            if (section.Status != "Approved")
            {
                section.Status = "Approved";
                section.TaskStatus = "Closed";
                _context.APQPSections.Update(section);
                await _context.SaveChangesAsync();
            }
            int projectId = section.ProjectId;
            string phaseName = section.PhaseName;
            var allSectionsInPhase = await _context.APQPSections
              .Where(s => s.ProjectId == projectId && s.PhaseName == phaseName)
              .ToListAsync();
                bool allRelevantSectionsApproved = allSectionsInPhase
                .Where(s => s.TaskStatus != "N/A")
                .All(s => s.Status == "Approved");
            if (allRelevantSectionsApproved)
            {
                var project = await _context.APQPProjects.FindAsync(projectId);
                if (project == null) return;
                bool projectUpdated = false;
                _logger.LogInformation($"PROJECT CHECK: All relevant sections for Proj {projectId} / {phaseName} are Approved. Checking project status.");
                if (phaseName.Contains("Phase 1") && project.Phase1_Status != "Approved")
                {
                    project.Phase1_Status = "Approved";
                    projectUpdated = true;
                }
                else if (phaseName.Contains("Phase 2") && project.Phase2_Status != "Approved")
                {
                    project.Phase2_Status = "Approved";
                    projectUpdated = true;
                }
                else if (phaseName.Contains("Phase 3") && project.Phase3_Status != "Approved")
                {
                    project.Phase3_Status = "Approved";
                    projectUpdated = true;
                }
                if (projectUpdated)
                {
                    _context.APQPProjects.Update(project);
                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"PROJECT UPDATED: Proj {projectId} / {phaseName} status set to Approved.");
                }
            }
        }
        [HttpGet]
        public async Task<IActionResult> DownloadFile(int sectionId)
        {
            var section = await _context.APQPSections.FindAsync(sectionId);
            if (section == null || string.IsNullOrEmpty(section.UploadedFilePath))
            {
                return NotFound("Section atau path file tidak ditemukan.");
            }
            try
            {
                byte[] fileBytes = await _ftpService.DownloadFileAsync(section.UploadedFilePath);
                string fileName = Path.GetFileName(section.UploadedFilePath);
                return File(fileBytes, "application/octet-stream", fileName);
            }
            catch (FileNotFoundException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
        [HttpPost]
        public async Task<IActionResult> SignOffPhase(int projectId, string phaseName, DateTime approvalDate)
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var currentManagerId) || currentManagerId == 0)
            {
                return Unauthorized("User ID not found or invalid.");
            }
            if (projectId == 0 || string.IsNullOrEmpty(phaseName))
            {
                TempData["ErrorMessage"] = "Data tidak lengkap.";
                return RedirectToAction("Index");
            }
            try
            {
                var project = await _context.APQPProjects.FindAsync(projectId);
                if (project == null)
                {
                    TempData["ErrorMessage"] = "Project not found.";
                    return RedirectToAction("Index");
                }
                DateTime staffSignOffDate;
                if (phaseName.Contains("Phase 1") && project.Phase1_SignOffDate.HasValue)
                {
                    staffSignOffDate = project.Phase1_SignOffDate.Value;
                }
                else if (phaseName.Contains("Phase 2") && project.Phase2_SignOffDate.HasValue)
                {
                    staffSignOffDate = project.Phase2_SignOffDate.Value;
                }
                else if (phaseName.Contains("Phase 3") && project.Phase3_SignOffDate.HasValue)
                {
                    staffSignOffDate = project.Phase3_SignOffDate.Value;
                }
                else
                {
                    _logger.LogWarning("SignOffPhase: Project {ProjectId} Phase {PhaseName} has no Staff-set SignOffDate. Defaulting to Today.", projectId, phaseName);
                    staffSignOffDate = DateTime.Today;
                }
                var manager = await _context.Users.Include(u => u.Role).Include(u => u.Department)
                    .FirstOrDefaultAsync(u => u.UserId == currentManagerId);
                if (manager == null) return RedirectToAction("Index");
                string safeName = Regex.Replace(manager.Fullname, @"\s+", "");
                string signatureFileName = $"{manager.Role.RoleName}_{manager.Department.DepartmentName}_{safeName}.png";
                string signaturePath = $"/APQP/images/{signatureFileName}";
                var existingApproval = await _context.PhaseApprovals.FirstOrDefaultAsync(pa =>
                    pa.ProjectId == projectId && pa.PhaseName == phaseName && pa.ApproverUserId == currentManagerId);
                if (existingApproval != null)
                {
                    existingApproval.ApprovalDate = staffSignOffDate;
                    existingApproval.SignaturePath = signaturePath;
                    _context.PhaseApprovals.Update(existingApproval);
                }
                else
                {
                    var newApproval = new PhaseApproval
                    {
                        ProjectId = projectId,
                        PhaseName = phaseName,
                        ApproverUserId = currentManagerId,
                        ApprovalDate = staffSignOffDate,
                        SignaturePath = signaturePath
                    };
                    _context.PhaseApprovals.Add(newApproval);
                }
                await _context.SaveChangesAsync();
                await CheckIfPhaseIsFullyApproved(projectId, phaseName);
                TempData["SuccessMessage"] = "Sign-off berhasil.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error on SignOffPhase");
                TempData["ErrorMessage"] = $"Error: {ex.Message}";
                return RedirectToAction("Index");
            }
        }
        private async Task CheckIfPhaseIsFullyApproved(int projectId, string phaseName)
        {
            var allApprovalsForPhase = await _context.PhaseApprovals
                .Where(pa => pa.ProjectId == projectId && pa.PhaseName == phaseName)
                .ToListAsync();
            if (!allApprovalsForPhase.Any())
            {
                _logger.LogWarning("CheckIfPhaseIsFullyApproved dipanggil untuk Proj {ProjectId} / {PhaseName} tetapi tidak ada data PhaseApproval.", projectId, phaseName);
                return;
            }
            bool allSigned = allApprovalsForPhase.All(pa => pa.ApprovalDate.HasValue);
            if (allSigned)
            {
                var project = await _context.APQPProjects.FindAsync(projectId);
                if (project != null)
                {
                    if (phaseName.Contains("Phase 1") && project.Phase1_Status != "Completed") project.Phase1_Status = "Completed";
                    else if (phaseName.Contains("Phase 2") && project.Phase2_Status != "Completed") project.Phase2_Status = "Completed";
                    else if (phaseName.Contains("Phase 3") && project.Phase3_Status != "Completed") project.Phase3_Status = "Completed";
                    _context.APQPProjects.Update(project);
                    await _context.SaveChangesAsync();
                    try
                    {
                        var creator = await _context.Users.FindAsync(project.CreatedByUserId);
                        if (creator != null && !string.IsNullOrEmpty(creator.Email))
                        {
                            var subject = $"[APQP COMPLETED] Phase Sign-Off Complete: {project.Description} - {phaseName}";
                            var body = new StringBuilder();
                            body.AppendLine($"<h3>Hello {creator.Fullname},</h3>");
                            body.AppendLine($"<p>This is to inform you that all selected departments have successfully signed-off on <b>{phaseName}</b> for the project <b>{project.Description} ({project.OSIE_PN})</b>.</p>");
                            body.AppendLine($"<p>The phase status has been updated to <b>Completed</b>.</p>");
                            body.AppendLine($"<p>You can view the project details here:</p>");
                            string projectUrl = $"{_baseUrl}/APQP/PhaseDetail?id={project.ProjectId}&phaseName={Uri.EscapeDataString(phaseName)}";
                            body.AppendLine($"<a href='{projectUrl}' style='display: inline-block; padding: 10px 15px; background-color: #28a745; color: white; text-decoration: none; border-radius: 5px;'>View Project</a>");
                            await _emailService.SendEmailAsync(new List<string> { creator.Email }, subject, body.ToString());
                            _logger.LogInformation("Sent phase completion email to creator {CreatorEmail} for project {ProjectId}", creator.Email, projectId);
                        }
                        else
                        {
                            _logger.LogWarning("Could not send phase completion email: Creator (ID: {CreatorId}) or email not found for project {ProjectId}.", project.CreatedByUserId, projectId);
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to send phase completion email to creator for project {ProjectId}", projectId);
                    }
                }
            }
        }
    }
}
