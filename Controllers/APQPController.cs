using APQPDashboard.Data;
using APQPDashboard.Models;
using APQPDashboard.Models.ViewModels;
using APQPDashboard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.StaticFiles;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace APQPDashboard.Controllers
{
    [Authorize]
    public class APQPController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IFtpService _ftpService;
        private readonly ILogger<APQPController> _logger;
        private readonly IEmailService _emailService;
        private readonly string _baseUrl;
        private readonly IPdfService _pdfService;
        public APQPController(AppDbContext context, IFtpService ftpService, ILogger<APQPController> logger, IEmailService emailService, IConfiguration configuration, IPdfService pdfService)
        {
            _context = context;
            _ftpService = ftpService;
            _logger = logger;
            _emailService = emailService;
            _pdfService = pdfService;
            _baseUrl = configuration.GetValue<string>("ApplicationSettings:BaseUrl") ?? "https://localhost:5001";
        }
        [HttpGet("APQP/ExportPdf/{projectId}")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> ExportPdf(int projectId)
        {
            var pdfBytes = await _pdfService.GenerateProjectSummaryPdfAsync(projectId);

            if (pdfBytes == null) return NotFound();
            var osiePn = await _context.APQPProjects
                .Where(p => p.ProjectId == projectId)
                .Select(p => p.OSIE_PN)
                .FirstOrDefaultAsync();

            var fileName = $"APQP_Summary_{osiePn ?? "Project"}_{DateTime.Now:yyyyMMdd_HHmmss}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }
        private List<UploadedFileViewModel> GetUploadedFilesFromPath(string uploadedFilePath)
        {
            uploadedFilePath = uploadedFilePath?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(uploadedFilePath))
                return new List<UploadedFileViewModel>();
            bool looksLikeJson = uploadedFilePath.StartsWith("[");
            if (looksLikeJson)
            {
                try
                {
                    return JsonSerializer.Deserialize<List<UploadedFileViewModel>>(uploadedFilePath) ?? new List<UploadedFileViewModel>();
                }
                catch (JsonException)
                {
                    return ParseSemicolonFallback(uploadedFilePath);
                }
            }
            else
            {
                return ParseSemicolonFallback(uploadedFilePath);
            }
        }
        [HttpGet("APQP/images/{fileName}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetSignatureImage(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return BadRequest();
            }
            string ftpPath = $"/AD/APQP/Signatures/{fileName}";
            try
            {
                byte[] fileBytes = await _ftpService.DownloadFileAsync(ftpPath);
                string contentType = "image/png";
                var provider = new FileExtensionContentTypeProvider();
                if (provider.TryGetContentType(fileName, out var mimeType))
                {
                    contentType = mimeType;
                }
                return File(fileBytes, contentType);
            }
            catch (FileNotFoundException ex)
            {
                _logger.LogWarning(ex, "GetSignatureImage failed: File not found at {FtpPath}", ftpPath);
                return NotFound();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting signature image from {FtpPath}", ftpPath);
                return StatusCode(500);
            }
        }
        [HttpGet("APQP/DownloadFile")]
        [AllowAnonymous]
        public async Task<IActionResult> DownloadFile(string ftpPath)
        {
            if (string.IsNullOrEmpty(ftpPath))
            {
                return BadRequest("File path is required.");
            }
            try
            {
                byte[] fileBytes = await _ftpService.DownloadFileAsync(ftpPath);
                string fileName = Path.GetFileName(ftpPath);
                string contentType = "application/octet-stream";
                var provider = new FileExtensionContentTypeProvider();
                if (provider.TryGetContentType(fileName, out var MimeType))
                {
                    contentType = MimeType;
                }
                return File(fileBytes, contentType, fileName);
            }
            catch (FileNotFoundException ex)
            {
                _logger.LogWarning(ex, "DownloadFile failed: File not found at {FtpPath}", ftpPath);
                return NotFound("File not found on server.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error downloading file from {FtpPath}", ftpPath);
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
        [HttpPost("APQP/DeleteSectionFile")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> DeleteSectionFile(int sectionId, string ftpPath)
        {
            if (string.IsNullOrEmpty(ftpPath) || sectionId == 0)
            {
                return Json(new { success = false, message = "Invalid data." });
            }
            var section = await _context.APQPSections.FindAsync(sectionId);
            if (section == null)
            {
                return NotFound(new { success = false, message = "Section not found." });
            }
            if (string.IsNullOrEmpty(section.UploadedFilePath))
            {
                return Json(new { success = false, message = "Section has no files." });
            }
            try
            {
                await _ftpService.DeleteFileAsync(ftpPath);
                string uploadedFilePath = section.UploadedFilePath?.Trim() ?? string.Empty;
                if (string.IsNullOrEmpty(uploadedFilePath))
                    return Json(new { success = true, message = "File deleted successfully. (Section was empty)" });
                bool looksLikeJson = uploadedFilePath.StartsWith("[");
                if (looksLikeJson)
                {
                    var fileList = JsonSerializer.Deserialize<List<UploadedFileViewModel>>(uploadedFilePath) ?? new List<UploadedFileViewModel>();
                    fileList.RemoveAll(file => file.FtpPath.Equals(ftpPath, StringComparison.OrdinalIgnoreCase));
                    section.UploadedFilePath = fileList.Any() ? JsonSerializer.Serialize(fileList) : null;
                }
                else
                {
                    var fileList = uploadedFilePath.Split(';', StringSplitOptions.RemoveEmptyEntries).ToList();
                    fileList.RemoveAll(path => path.Equals(ftpPath, StringComparison.OrdinalIgnoreCase));
                    section.UploadedFilePath = fileList.Any() ? string.Join(";", fileList) : null;
                }
                if (section.UploadedFilePath == null)
                {
                    section.Status = "Pending";
                }
                _context.APQPSections.Update(section);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "File deleted successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting file {FtpPath} for section {SectionId}", ftpPath, sectionId);
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }
        [Authorize(Roles = "Staff")]
        [HttpGet("APQP/Create")]
        public IActionResult Create()
        {
            return View();
        }
        [Authorize(Roles = "Staff")]
        [HttpPost("APQP/Create")]
        public async Task<IActionResult> Create(CreateAPQPViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var userId) || userId == 0)
            {
                return Unauthorized("User ID not found or invalid.");
            }
            int customerId;
            var customerName = model.CustomerName.Trim();
            var existingCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerName.ToLower() == customerName.ToLower());
            if (existingCustomer != null)
            {
                customerId = existingCustomer.CustomerId;
            }
            else
            {
                var newCustomer = new Customer { CustomerName = customerName };
                _context.Customers.Add(newCustomer);
                await _context.SaveChangesAsync();
                customerId = newCustomer.CustomerId;
            }
            var newProject = new APQPProject
            {
                CustomerId = customerId,
                OSIE_PN = model.OSIE_PN,
                Customer_PN = model.Customer_PN,
                Description = model.Description,
                CreatedByUserId = userId,
                IsVisibleOnHome = false,
                Phase1_Status = "On Progress",
                Phase2_Status = "On Progress",
                Phase3_Status = "On Progress"
            };
            _context.APQPProjects.Add(newProject);
            await _context.SaveChangesAsync();
            return RedirectToAction("PhaseDetail", new { id = newProject.ProjectId, phaseName = "Phase 1 (Plan and Define)" });
        }
        [AllowAnonymous]
        [HttpGet("APQP/PhaseDetail")]
        public async Task<IActionResult> PhaseDetail(int id, [FromQuery] string phaseName)
        {
            try
            {
                var project = _context.APQPProjects
                                .Include(p => p.Customer)
                                .Include(p => p.Phase1_VoiceOfCustomer).ThenInclude(v => v.BuildSchedules)
                                .Include(p => p.Phase1_VoiceOfCustomer).ThenInclude(v => v.ShipmentSchedules)
                                .Include(p => p.Phase1_Assumptions)
                                .Include(p => p.Phase1_Conclusion)
                                .Include(p => p.Phase1_ItemRemarks)
                                .Include(p => p.Phase2_Conclusion)
                                .Include(p => p.Phase3_BuildDetail).ThenInclude(b => b.BuildStages)
                                .Include(p => p.Phase3_BuildDetail).ThenInclude(b => b.Shipments)
                                .Include(p => p.Phase3_Conclusion)
                                .Include(p => p.PhaseApprovals).ThenInclude(pa => pa.ApproverUser).ThenInclude(u => u.Department)
                                .Include(p => p.PhaseApprovals).ThenInclude(pa => pa.ApproverUser).ThenInclude(u => u.Role)
                                .FirstOrDefault(p => p.ProjectId == id);
                if (project == null) return NotFound();
                string fullPhaseName = GetPhaseFullName(phaseName);
                ViewData["FullPhaseName"] = fullPhaseName;
                bool isStaff = User.IsInRole("Staff");
                bool isManager = User.IsInRole("Manager");
                bool isEditable = isStaff;
                if (isEditable)
                {
                    if (fullPhaseName == "Phase 2 (Process Design & Dev)")
                    {
                        var phase1Tasks = _context.APQPSections.Where(s => s.ProjectId == id && s.PhaseName == "Phase 1 (Plan and Define)");
                        if (await phase1Tasks.AnyAsync(s => s.TaskStatus == "Open"))
                        {
                            isEditable = false;
                        }
                    }
                    else if (fullPhaseName == "Phase 3 (Process Validation)")
                    {
                        var phase2Tasks = _context.APQPSections.Where(s => s.ProjectId == id && s.PhaseName == "Phase 2 (Process Design & Dev)");
                        if (await phase2Tasks.AnyAsync(s => s.TaskStatus == "Open"))
                        {
                            isEditable = false;
                        }
                    }
                }
                var fileSections = GetSectionsForPhase(fullPhaseName);
                var existingSectionNames = await _context.APQPSections
                    .Where(s => s.ProjectId == id && s.PhaseName == fullPhaseName)
                    .Select(s => s.SectionName)
                    .ToListAsync();
                var sectionsToCreate = new List<APQPSection>();
                foreach (var sectionName in fileSections)
                {
                    if (!existingSectionNames.Contains(sectionName))
                    {
                        sectionsToCreate.Add(new APQPSection
                        {
                            ProjectId = id,
                            PhaseName = fullPhaseName,
                            SectionName = sectionName,
                            Status = "Pending",
                            TaskStatus = "Open",
                            IsDefault = true
                        });
                    }
                }
                if (sectionsToCreate.Any())
                {
                    _context.APQPSections.AddRange(sectionsToCreate);
                    await _context.SaveChangesAsync();
                }
                var allDbSections = await _context.APQPSections
                    .Where(s => s.ProjectId == id && s.PhaseName == fullPhaseName)
                    .ToListAsync();
                var userIdClaim_PhaseDetail = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdClaim_PhaseDetail, out var currentManagerId))
                {
                    currentManagerId = 0;
                }
                var allApprovals = project.PhaseApprovals.ToList();
                var currentPhaseApprovals = allApprovals.Where(pa => pa.PhaseName == fullPhaseName).ToList();
                var currentManagerApproval = isManager ? allApprovals.FirstOrDefault(pa => pa.PhaseName == fullPhaseName && pa.ApproverUserId == currentManagerId) : null;
                var viewModel = new APQPDashboard.Models.ViewModels.PhaseDetailViewModel
                {
                    Project = project,
                    PhaseName = fullPhaseName,
                    DisplaySections = new List<SectionViewModel>(),
                    IsEditable = isEditable,
                    IsManager = isManager,
                    CurrentPhaseApprovals = currentPhaseApprovals,
                    CurrentManagerApproval = currentManagerApproval,
                    VoCData = project.Phase1_VoiceOfCustomer,
                    BuildSchedules = project.Phase1_VoiceOfCustomer?.BuildSchedules?.ToList() ?? new List<Phase1_BuildSchedule>(),
                    ShipmentSchedules = project.Phase1_VoiceOfCustomer?.ShipmentSchedules?.ToList() ?? new List<Phase1_ShipmentSchedule>(),
                    Assumptions = project.Phase1_Assumptions?.ToList() ?? new List<Phase1_Assumption>(),
                    ConclusionData = project.Phase1_Conclusion,
                    ItemRemarks = project.Phase1_ItemRemarks?.ToList() ?? new List<Phase1_ItemRemark>(),
                    ConclusionData_Phase2 = project.Phase2_Conclusion,
                    BuildDetailData = project.Phase3_BuildDetail,
                    BuildStages = project.Phase3_BuildDetail?.BuildStages?.ToList() ?? new List<Phase3_BuildStage>(),
                    Shipments = project.Phase3_BuildDetail?.Shipments?.ToList() ?? new List<Phase3_Shipment>(),
                    ConclusionData_Phase3 = project.Phase3_Conclusion
                };
                if (fullPhaseName == "Phase 1 (Plan and Define)") await InitializePhase1Data(project, viewModel);
                else if (fullPhaseName == "Phase 2 (Process Design & Dev)") await InitializePhase2Data(project, viewModel);
                else if (fullPhaseName == "Phase 3 (Process Validation)") await InitializePhase3Data(project, viewModel);
                char currentLetter = 'A';
                string projectIdStr = project.ProjectId.ToString();
                if (fullPhaseName == "Phase 1 (Plan and Define)")
                {
                    var vocDb = allDbSections.FirstOrDefault(s => s.SectionName == "Voice of Customer");
                    var vocVm = MapSectionToViewModel(vocDb, isEditable, projectIdStr, fullPhaseName, Url);
                    if (vocVm != null)
                    {
                        vocVm.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(vocVm);
                    }
                    var asmDb = allDbSections.FirstOrDefault(s => s.SectionName == "Assumptions");
                    var asmVm = MapSectionToViewModel(asmDb, isEditable, projectIdStr, fullPhaseName, Url);
                    if (asmVm != null)
                    {
                        asmVm.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(asmVm);
                    }
                    var bomParentVm = new SectionViewModel
                    {
                        SectionName = "Preliminary BOM and Documents",
                        Letter = $"{currentLetter++}.",
                        IsParentSection = true,
                        IsEditable = isEditable
                    };
                    var bomChildrenNames = new[] { "BOM", "Assembly drawing", "PCB Gerber File", "Schematics" };
                    var bomChildrenDb = allDbSections.Where(s => bomChildrenNames.Contains(s.SectionName)).ToList();
                    bool allChildrenDone = bomChildrenDb.Count == bomChildrenNames.Length && bomChildrenDb.Count > 0;
                    foreach (var childDb in bomChildrenDb)
                    {
                        var childVm = MapSectionToViewModel(childDb, isEditable, projectIdStr, fullPhaseName, Url);
                        if (childVm == null) continue;
                        bomParentVm.SubSections.Add(childVm);
                        bool isDone = (childVm.TaskStatus == "N/A") ||
                                    (childVm.TaskStatus == "Closed") ||
                                    (childVm.ApprovalStatus.ToLower() == "approved");
                        if (!isDone) allChildrenDone = false;
                    }
                    var (parentStatus, parentClass) = CalculateDisplayStatus(null, allChildrenDone ? "Closed" : "Open");
                    bomParentVm.DisplayStatus = parentStatus;
                    bomParentVm.StatusClass = parentClass;
                    viewModel.DisplaySections.Add(bomParentVm);
                    var defaultFileSections = new[] {
                        "OSIE System BOM",
                        "Preliminary listing of Product Characters",
                        "Lesson Learnt from Similar products",
                        "Feasibility Study include Risk Analysis"
                    };
                    foreach (var sectionName in defaultFileSections)
                    {
                        var dbSection = allDbSections.FirstOrDefault(s => s.SectionName == sectionName);
                        var vmSection = MapSectionToViewModel(dbSection, isEditable, projectIdStr, fullPhaseName, Url);
                        if (vmSection != null)
                        {
                            vmSection.Letter = $"{currentLetter++}.";
                            viewModel.DisplaySections.Add(vmSection);
                        }
                    }
                    var customSections = allDbSections
                        .Where(s => !s.IsDefault)
                        .OrderBy(s => s.SectionId);
                    foreach (var dbSection in customSections)
                    {
                        var vmSection = MapSectionToViewModel(dbSection, isEditable, projectIdStr, fullPhaseName, Url);
                        vmSection.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(vmSection);
                    }
                    var conDb = allDbSections.FirstOrDefault(s => s.SectionName == "Conclusion");
                    var conVm = MapSectionToViewModel(conDb, isEditable, projectIdStr, fullPhaseName, Url);
                    if (conVm != null)
                    {
                        conVm.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(conVm);
                    }
                    var subDb = allDbSections.FirstOrDefault(s => s.SectionName == "Sub-Sections (Manpower, Machine, etc)");
                    var subVm = MapSectionToViewModel(subDb, isEditable, projectIdStr, fullPhaseName, Url);
                    if (subVm != null)
                    {
                        subVm.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(subVm);
                    }
                }
                else if (fullPhaseName == "Phase 2 (Process Design & Dev)")
                {
                    var p2Sections = new[] {
                        "Floor plan layout", "PFC/ PCP/ PFMEA", "Process instruction", "MSA Plan",
                        "Capacity Study Plan", "Packaging Requirements", "Build Readiness"
                    };
                    foreach (var sectionName in p2Sections)
                    {
                        var dbSection = allDbSections.FirstOrDefault(s => s.SectionName == sectionName);
                        var vmSection = MapSectionToViewModel(dbSection, isEditable, projectIdStr, fullPhaseName, Url);
                        if (vmSection != null)
                        {
                            vmSection.Letter = $"{currentLetter++}.";
                            viewModel.DisplaySections.Add(vmSection);
                        }
                    }
                    var customSections = allDbSections.Where(s => !s.IsDefault).OrderBy(s => s.SectionId);
                    foreach (var dbSection in customSections)
                    {
                        var vmSection = MapSectionToViewModel(dbSection, isEditable, projectIdStr, fullPhaseName, Url);
                        vmSection.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(vmSection);
                    }
                    var conDb = allDbSections.FirstOrDefault(s => s.SectionName == "Conclusion");
                    var conVm = MapSectionToViewModel(conDb, isEditable, projectIdStr, fullPhaseName, Url);
                    if (conVm != null)
                    {
                        conVm.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(conVm);
                    }
                }
                else if (fullPhaseName == "Phase 3 (Process Validation)")
                {
                    var buildDb = allDbSections.FirstOrDefault(s => s.SectionName == "Build Details");
                    var buildVm = MapSectionToViewModel(buildDb, isEditable, projectIdStr, fullPhaseName, Url);
                    if (buildVm != null)
                    {
                        buildVm.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(buildVm);
                    }
                    var p3Sections = new[] {
                        "MSA Evaluation", "Process Capability Study", "Material Flow", "Build Report/PPAP",
                        "Customer Feedback", "Production CP/PFMEA & Process Instructions",
                        "Product Quality Planning Summary and Sign Off", "PSW Approval/Customer Approval"
                    };
                    foreach (var sectionName in p3Sections)
                    {
                        var dbSection = allDbSections.FirstOrDefault(s => s.SectionName == sectionName);
                        var vmSection = MapSectionToViewModel(dbSection, isEditable, projectIdStr, fullPhaseName, Url);
                        if (vmSection != null)
                        {
                            vmSection.Letter = $"{currentLetter++}.";
                            viewModel.DisplaySections.Add(vmSection);
                        }
                    }
                    var customSections = allDbSections
                        .Where(s => !s.IsDefault && s.SectionName != "Validation Sign off checklist" && s.SectionName != "Hand Over checklist NPI to Mass-Production")
                        .OrderBy(s => s.SectionId);
                    foreach (var dbSection in customSections)
                    {
                        var vmSection = MapSectionToViewModel(dbSection, isEditable, projectIdStr, fullPhaseName, Url);
                        vmSection.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(vmSection);
                    }
                    var conDb = allDbSections.FirstOrDefault(s => s.SectionName == "Conclusion");
                    var conVm = MapSectionToViewModel(conDb, isEditable, projectIdStr, fullPhaseName, Url);
                    if (conVm != null)
                    {
                        conVm.Letter = $"{currentLetter++}.";
                        viewModel.DisplaySections.Add(conVm);
                    }
                    var signOffSections = new[] { "Validation Sign off checklist", "Hand Over checklist NPI to Mass-Production" };
                    foreach (var sectionName in signOffSections)
                    {
                        var dbSection = allDbSections.FirstOrDefault(s => s.SectionName == sectionName);
                        var vmSection = MapSectionToViewModel(dbSection, isEditable, projectIdStr, fullPhaseName, Url);
                        if (vmSection != null)
                        {
                            vmSection.Letter = $"{currentLetter++}.";
                            viewModel.DisplaySections.Add(vmSection);
                        }
                    }
                }
                return View(viewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "FATAL ERROR on APQPController.PhaseDetail");
                var errorMessages = new StringBuilder();
                Exception? currentEx = ex;
                while (currentEx != null)
                {
                    errorMessages.AppendLine(currentEx.Message);
                    errorMessages.AppendLine(currentEx.StackTrace);
                    errorMessages.AppendLine("---");
                    currentEx = currentEx.InnerException;
                }
                return Content($"<h1>Error: Gagal memuat PhaseDetail</h1><pre>{errorMessages.ToString()}</pre>", "text/html");
            }
        }
        private async Task InitializePhase1Data(APQPProject project, PhaseDetailViewModel viewModel)
        {
            if (viewModel.VoCData == null)
            {
                viewModel.VoCData = new Phase1_VoiceOfCustomer { ProjectId = project.ProjectId };
                _context.Phase1_VoiceOfCustomers.Add(viewModel.VoCData);
            }
            if (viewModel.ConclusionData == null)
            {
                viewModel.ConclusionData = new Phase1_Conclusion { ProjectId = project.ProjectId };
                _context.Phase1_Conclusions.Add(viewModel.ConclusionData);
            }
            if (!viewModel.ItemRemarks.Any())
            {
                var defaultItems = new List<string> { "Manpower", "Machine", "Method", "Material", "Environment" };
                foreach (var item in defaultItems)
                {
                    var newItem = new Phase1_ItemRemark
                    {
                        ProjectId = project.ProjectId,
                        ItemName = item,
                        IsDefault = true
                    };
                    _context.Phase1_ItemRemarks.Add(newItem);
                    viewModel.ItemRemarks.Add(newItem);
                }
            }
            await _context.SaveChangesAsync();
        }
        private async Task InitializePhase2Data(APQPProject project, PhaseDetailViewModel viewModel)
        {
            if (viewModel.ConclusionData_Phase2 == null)
            {
                viewModel.ConclusionData_Phase2 = new Phase2_Conclusion { ProjectId = project.ProjectId };
                _context.Phase2_Conclusions.Add(viewModel.ConclusionData_Phase2);
                await _context.SaveChangesAsync();
            }
        }
        private async Task InitializePhase3Data(APQPProject project, PhaseDetailViewModel viewModel)
        {
            if (viewModel.BuildDetailData == null)
            {
                viewModel.BuildDetailData = new Phase3_BuildDetail { ProjectId = project.ProjectId };
                _context.Phase3_BuildDetails.Add(viewModel.BuildDetailData);
            }
            if (viewModel.ConclusionData_Phase3 == null)
            {
                viewModel.ConclusionData_Phase3 = new Phase3_Conclusion { ProjectId = project.ProjectId };
                _context.Phase3_Conclusions.Add(viewModel.ConclusionData_Phase3);
            }
            await _context.SaveChangesAsync();
        }
        [HttpPost("APQP/UploadSectionFile")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> UploadSectionFile(List<IFormFile> files, int projectId, string phaseName, string sectionName, string? remarks)
        {
            if (files == null || files.Count == 0) return Json(new { success = false, message = "No files selected." });
            var project = _context.APQPProjects.Include(p => p.Customer).FirstOrDefault(p => p.ProjectId == projectId);
            if (project == null) return Json(new { success = false, message = "Project not found." });
            var section = await _context.APQPSections.FirstOrDefaultAsync(s => s.ProjectId == projectId && s.PhaseName == phaseName && s.SectionName == sectionName);
            if (section == null) return Json(new { success = false, message = "Section not found." });
            string safeSectionName = sectionName.Replace("/", "-");
            try
            {
                var existingFiles = new List<UploadedFileViewModel>();
                if (!string.IsNullOrEmpty(section.UploadedFilePath))
                {
                    existingFiles = JsonSerializer.Deserialize<List<UploadedFileViewModel>>(section.UploadedFilePath) ?? new List<UploadedFileViewModel>();
                }
                foreach (var file in files)
                {
                    if (file.Length > 0)
                    {
                        string ftpPath = await _ftpService.UploadFileAsync(file, project.Customer.CustomerName, project.OSIE_PN, phaseName, safeSectionName);
                        string fileRemarks = (existingFiles.Count == 0 && !string.IsNullOrEmpty(remarks)) ? remarks : "";
                        existingFiles.Add(new UploadedFileViewModel
                        {
                            FileName = file.FileName,
                            FtpPath = ftpPath,
                            Remarks = fileRemarks
                        });
                    }
                }
                if (!existingFiles.Any()) return Json(new { success = false, message = "No valid files uploaded." });
                section.UploadedFilePath = JsonSerializer.Serialize(existingFiles);
                section.Status = "Uploaded";
                section.TaskStatus = "Closed";
                section.DueDate = null;
                section.RejectionComments = null;
                _context.APQPSections.Update(section);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = $"{files.Count} file(s) uploaded successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Upload failed");
                string errorMessage = ex.InnerException != null && ex.InnerException.Message != ex.Message
                    ? ex.InnerException.Message
                    : ex.Message;
                if (errorMessage.Contains("550"))
                {
                    errorMessage = "FTP Error 550: Access Denied. Check write permissions on the server path.";
                }
                else if (errorMessage.Contains("425"))
                {
                    errorMessage = "FTP Error 425: Cannot open data connection. Check firewall settings (Passive Mode issues).";
                }
                return Json(new { success = false, message = $"Error: {errorMessage}" });
            }
        }
        [HttpPost("APQP/UpdateSectionTaskStatus")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> UpdateSectionTaskStatus(int sectionId, string taskStatus, DateTime? dueDate)
        {
            var section = await _context.APQPSections.FindAsync(sectionId);
            if (section == null) return NotFound();
            section.TaskStatus = taskStatus;
            if (taskStatus == "Open")
            {
                section.DueDate = dueDate;
            }
            else
            {
                section.DueDate = null;
                if (taskStatus == "Closed" && section.Status == "Pending")
                {
                }
            }
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/SaveVoC")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SaveVoC([Bind(Prefix = "VoCData")] Phase1_VoiceOfCustomer formData)
        {
            if (formData.Id == 0)
            {
                return BadRequest(new { success = false, message = "Invalid VoC ID." });
            }
            var voc = await _context.Phase1_VoiceOfCustomers.FindAsync(formData.Id);
            if (voc == null)
            {
                return NotFound(new { success = false, message = "VoC record not found." });
            }
            voc.ReleaseOfDocumentsDate = formData.ReleaseOfDocumentsDate;
            voc.ProjectKickOffDate = formData.ProjectKickOffDate;
            voc.QtyToBuild = formData.QtyToBuild;
            try
            {
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving VoC data for Id {VoCId}", formData.Id);
                return Json(new { success = false, message = "Error saving data." });
            }
        }
        [HttpPost("APQP/AddBuildSchedule")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> AddBuildSchedule(int vocId, string buildName, DateTime buildDate, int? qtyBuild)
        {
            var build = new Phase1_BuildSchedule
            {
                VoiceOfCustomerId = vocId,
                BuildName = buildName,
                BuildDate = buildDate,
                QtyBuild = qtyBuild
            };
            _context.Phase1_BuildSchedules.Add(build);
            await _context.SaveChangesAsync();
            return Json(new
            {
                success = true,
                id = build.Id,
                name = build.BuildName,
                date = build.BuildDate?.ToString("yyyy-MM-dd"),
                qty = build.QtyBuild
            });
        }
        [HttpPost("APQP/AddAssumption")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> AddAssumption(int projectId, string assumptionText)
        {
            var assumption = new Phase1_Assumption
            {
                ProjectId = projectId,
                AssumptionText = assumptionText
            };
            _context.Phase1_Assumptions.Add(assumption);
            await _context.SaveChangesAsync();
            return Json(new { success = true, id = assumption.Id, text = assumption.AssumptionText });
        }
        [HttpPost("APQP/SaveConclusion")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SaveConclusion(int conclusionId, string conclusionText)
        {
            var conclusion = await _context.Phase1_Conclusions.FindAsync(conclusionId);
            if (conclusion == null) return NotFound();
            conclusion.ConclusionText = conclusionText;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/SaveConclusion_Phase2")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SaveConclusion_Phase2(int conclusionId, string conclusionText)
        {
            var conclusion = await _context.Phase2_Conclusions.FindAsync(conclusionId);
            if (conclusion == null) return NotFound();
            conclusion.ConclusionText = conclusionText;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/SaveBuildDetail")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SaveBuildDetail([Bind(Prefix = "BuildDetailData")] Phase3_BuildDetail formData)
        {
            if (formData.Id == 0)
            {
                return BadRequest(new { success = false, message = "Invalid BuildDetail ID." });
            }
            var detail = await _context.Phase3_BuildDetails.FindAsync(formData.Id);
            if (detail == null)
            {
                return NotFound(new { success = false, message = "BuildDetail record not found." });
            }
            detail.PPAPBuildQty = formData.PPAPBuildQty;
            detail.QtyBuild = formData.QtyBuild;
            detail.QtyShipment = formData.QtyShipment;
            try
            {
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving BuildDetail data for Id {DetailId}", formData.Id);
                return Json(new { success = false, message = "Error saving data." });
            }
        }
        [HttpPost("APQP/AddBuildStage")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> AddBuildStage(int buildDetailId, DateTime buildDate)
        {
            var stage = new Phase3_BuildStage
            {
                BuildDetailId = buildDetailId,
                BuildDate = buildDate
            };
            _context.Phase3_BuildStages.Add(stage);
            await _context.SaveChangesAsync();
            return Json(new { success = true, id = stage.Id, date = stage.BuildDate.ToString("yyyy-MM-dd") });
        }
        [HttpPost("APQP/AddShipmentDate")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> AddShipmentDate(int buildDetailId, DateTime shipmentDate)
        {
            var shipment = new Phase3_Shipment
            {
                BuildDetailId = buildDetailId,
                ShipmentDate = shipmentDate
            };
            _context.Phase3_Shipments.Add(shipment);
            await _context.SaveChangesAsync();
            return Json(new { success = true, id = shipment.Id, date = shipment.ShipmentDate.ToString("yyyy-MM-dd") });
        }
        [HttpPost("APQP/SaveConclusion_Phase3")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SaveConclusion_Phase3(int conclusionId, string conclusionText)
        {
            var conclusion = await _context.Phase3_Conclusions.FindAsync(conclusionId);
            if (conclusion == null) return NotFound();
            conclusion.ConclusionText = conclusionText;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/EditBuildSchedule")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> EditBuildSchedule(int id, string buildName, DateTime buildDate, int? qtyBuild)
        {
            var item = await _context.Phase1_BuildSchedules.FindAsync(id);
            if (item == null) return NotFound();
            item.BuildName = buildName;
            item.BuildDate = buildDate;
            item.QtyBuild = qtyBuild;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/DeleteBuildSchedule")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> DeleteBuildSchedule(int id)
        {
            var item = await _context.Phase1_BuildSchedules.FindAsync(id);
            if (item == null) return NotFound();
            _context.Phase1_BuildSchedules.Remove(item);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/SaveAssumption")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SaveAssumption(int id, string assumptionText)
        {
            var item = await _context.Phase1_Assumptions.FindAsync(id);
            if (item == null) return NotFound();
            item.AssumptionText = assumptionText;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/DeleteAssumption")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> DeleteAssumption(int id)
        {
            var item = await _context.Phase1_Assumptions.FindAsync(id);
            if (item == null) return NotFound();
            _context.Phase1_Assumptions.Remove(item);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/DeleteItemRemark")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> DeleteItemRemark(int id)
        {
            var item = await _context.Phase1_ItemRemarks.FindAsync(id);
            if (item == null) return NotFound();
            if (item.IsDefault)
            {
                return Json(new { success = false, message = "Default items cannot be deleted." });
            }
            _context.Phase1_ItemRemarks.Remove(item);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/EditBuildStage")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> EditBuildStage(int id, DateTime buildDate)
        {
            var item = await _context.Phase3_BuildStages.FindAsync(id);
            if (item == null) return NotFound();
            item.BuildDate = buildDate;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/DeleteBuildStage")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> DeleteBuildStage(int id)
        {
            var item = await _context.Phase3_BuildStages.FindAsync(id);
            if (item == null) return NotFound();
            _context.Phase3_BuildStages.Remove(item);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/EditShipmentDate")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> EditShipmentDate(int id, DateTime shipmentDate)
        {
            var item = await _context.Phase3_Shipments.FindAsync(id);
            if (item == null) return NotFound();
            item.ShipmentDate = shipmentDate;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/DeleteShipmentDate")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> DeleteShipmentDate(int id)
        {
            var item = await _context.Phase3_Shipments.FindAsync(id);
            if (item == null) return NotFound();
            _context.Phase3_Shipments.Remove(item);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/AddShipmentSchedule")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> AddShipmentSchedule(int vocId, DateTime shipmentDate, int? qtyShipment, string? remarks)
        {
            var shipment = new Phase1_ShipmentSchedule
            {
                VoiceOfCustomerId = vocId,
                ShipmentDate = shipmentDate,
                QtyShipment = qtyShipment,
                Remarks = remarks
            };
            _context.Phase1_ShipmentSchedules.Add(shipment);
            await _context.SaveChangesAsync();
            return Json(new
            {
                success = true,
                id = shipment.Id,
                date = shipment.ShipmentDate?.ToString("yyyy-MM-dd"),
                qty = shipment.QtyShipment,
                remarks = shipment.Remarks
            });
        }
        [HttpPost("APQP/EditShipmentSchedule")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> EditShipmentSchedule(int id, DateTime shipmentDate, int? qtyShipment, string? remarks)
        {
            var item = await _context.Phase1_ShipmentSchedules.FindAsync(id);
            if (item == null) return NotFound();
            item.ShipmentDate = shipmentDate;
            item.QtyShipment = qtyShipment;
            item.Remarks = remarks;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/DeleteShipmentSchedule")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> DeleteShipmentSchedule(int id)
        {
            var item = await _context.Phase1_ShipmentSchedules.FindAsync(id);
            if (item == null) return NotFound();
            _context.Phase1_ShipmentSchedules.Remove(item);
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/CompleteAPQP")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> CompleteAPQP(int projectId)
        {
            var project = await _context.APQPProjects.FindAsync(projectId);
            if (project == null) return NotFound();
            if (project.Phase1_Status != "Completed" ||
                project.Phase2_Status != "Completed" ||
                project.Phase3_Status != "Completed")
            {
                return Json(new { success = false, message = "All phases (1, 2, and 3) must be in 'Completed' status before the project can be closed." });
            }
            var allSections = await _context.APQPSections
                .Where(s => s.ProjectId == projectId)
                .ToListAsync();
            var openTasks = allSections.Where(s => s.TaskStatus == "Open").Select(s => $"{s.PhaseName}: {s.SectionName}").ToList();
            if (openTasks.Any())
            {
                return Json(new { success = false, message = "Cannot complete: The following sections still have 'Open' tasks: \n- " + string.Join("\n- ", openTasks) });
            }
            var requiredFileSections = new List<string> {
                "OSIE System BOM", "Feasibility Study include Risk Analysis", "BOM", "Assembly drawing", "PCB Gerber File", "Schematics",
                "Floor plan layout", "PFC/ PCP/ PFMEA", "Process instruction", "MSA Plan", "Capacity Study Plan", "Packaging Requirements", "Build Readiness",
                "MSA Evaluation", "Process Capability Study", "Material Flow", "Build Report/PPAP", "Customer Feedback", "Production CP/PFMEA & Process Instructions", "Product Quality Planning Summary and Sign Off", "PSW Approval/Customer Approval", "Validation Sign off checklist", "Hand Over checklist NPI to Mass-Production"
            };
            var missingFiles = new List<string>();
            foreach (var sectionName in requiredFileSections.Distinct())
            {
                var dbSection = allSections.FirstOrDefault(s => s.SectionName == sectionName);
                if (dbSection != null)
                {
                    if (string.IsNullOrEmpty(dbSection.UploadedFilePath) &&
                        dbSection.TaskStatus != "N/A" &&
                        dbSection.TaskStatus != "Closed")
                    {
                        missingFiles.Add($"{dbSection.PhaseName}: {sectionName}");
                    }
                }
                else
                {
                    missingFiles.Add($"N/A: {sectionName} (Section not found in DB)");
                }
            }
            if (missingFiles.Any())
            {
                return Json(new { success = false, message = "Tidak dapat menyelesaikan: File hilang untuk bagian berikut (dan status bukan Closed/NA): \n- " + string.Join("\n- ", missingFiles) });
            }
            project.OverallStatus = "Completed";
            _context.APQPProjects.Update(project);
            await _context.SaveChangesAsync();
            return Json(new { success = true, message = "APQP Proyek berhasil diselesaikan!" });
        }
        [HttpPost("APQP/AddItemRemark")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> AddItemRemark(int projectId, string itemName)
        {
            var item = new Phase1_ItemRemark
            {
                ProjectId = projectId,
                ItemName = itemName,
                IsDefault = false
            };
            _context.Phase1_ItemRemarks.Add(item);
            await _context.SaveChangesAsync();
            return Json(new { success = true, id = item.Id, name = item.ItemName });
        }
        [HttpPost("APQP/SaveItemRemark")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SaveItemRemark(int remarkId, string remarks)
        {
            var item = await _context.Phase1_ItemRemarks.FindAsync(remarkId);
            if (item == null) return NotFound();
            item.Remarks = remarks;
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/SaveSectionRemarks")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SaveSectionRemarks(int sectionId, string remarks)
        {
            var section = await _context.APQPSections.FindAsync(sectionId);
            if (section == null)
            {
                return NotFound(new { success = false, message = "Section not found." });
            }
            try
            {
                section.Remarks = remarks;
                _context.APQPSections.Update(section);
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving remarks for section {SectionId}", sectionId);
                return Json(new { success = false, message = "Error saving remarks." });
            }
        }
        [HttpGet("APQP/GetManagersForApproval")]
        public IActionResult GetManagersForApproval()
        {
            var managersByDept = _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Where(u => u.Role.RoleName.Contains("Manager") && u.DepartmentId != null && u.Department != null)
                .GroupBy(u => u.Department.DepartmentName)
                .Select(g => new
                {
                    DepartmentName = g.Key,
                    Managers = g.Select(u => new { u.UserId, u.Fullname }).ToList()
                })
                .ToDictionary(
                    g => g.DepartmentName,
                    g => g.Managers
                );
            return Json(managersByDept);
        }
        [HttpPost("APQP/SubmitForApproval")]
        public async Task<IActionResult> SubmitForApproval(int projectId, string phaseName, List<int> sectionIds, List<int> approverIds)
        {
            var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdString, out var userId) || userId == 0)
            {
                return Unauthorized("User session expired or invalid.");
            }
            if (sectionIds == null || !sectionIds.Any())
                return Json(new { success = false, message = "No sections selected." });
            if (approverIds == null || !approverIds.Any())
                return Json(new { success = false, message = "Please select at least one Program Manager." });
            var selectedApprovers = await _context.Users
                .Include(u => u.Role)
                .Include(u => u.Department)
                .Where(u => approverIds.Contains(u.UserId))
                .ToListAsync();
            if (!selectedApprovers.Any())
                return Json(new { success = false, message = "Invalid Approvers selected." });
            var sections = await _context.APQPSections
                .Where(s => sectionIds.Contains(s.SectionId) && s.ProjectId == projectId)
                .ToListAsync();
            var oldRequests = await _context.ApprovalRequests
                .Where(ar => sectionIds.Contains(ar.SectionId) && ar.Status == "Pending")
                .ToListAsync();
            _context.ApprovalRequests.RemoveRange(oldRequests);
            List<ApprovalRequest> newRequests = new List<ApprovalRequest>();
            foreach (var section in sections)
            {
                section.Status = "Submitted";
                section.RejectionComments = null;
                foreach (var approver in selectedApprovers)
                {
                    newRequests.Add(new ApprovalRequest
                    {
                        SectionId = section.SectionId,
                        RequestorUserId = userId,
                        ApproverUserId = approver.UserId,
                        Status = "Pending",
                        Timestamp = DateTime.UtcNow
                    });
                }
            }
            var project = await _context.APQPProjects.FindAsync(projectId);
            if (project != null)
            {
                if (phaseName.Contains("Phase 1")) project.Phase1_Status = "Pending Approval";
                else if (phaseName.Contains("Phase 2")) project.Phase2_Status = "Pending Approval";
                else if (phaseName.Contains("Phase 3")) project.Phase3_Status = "Pending Approval";
                _context.APQPProjects.Update(project);
            }
            _context.APQPSections.UpdateRange(sections);
            _context.ApprovalRequests.AddRange(newRequests);
            await _context.SaveChangesAsync();
            try
            {
                var requestor = await _context.Users.FindAsync(userId);
                var approverEmails = selectedApprovers
                    .Select(a => a.Email)
                    .Where(e => !string.IsNullOrEmpty(e))
                    .ToList();
                var ccEmail = (requestor != null && !string.IsNullOrEmpty(requestor.Email)) ? new List<string> { requestor.Email } : null;
                if (approverEmails.Any())
                {
                    var subject = $"[APQP APPROVAL] New Request: {project?.Description} - {phaseName}";
                    var body = new StringBuilder();
                    body.AppendLine($"<h3>Hello Team,</h3>");
                    body.AppendLine($"<p><b>{requestor?.Fullname ?? "Staff"}</b> has submitted <b>{sections.Count} section(s)</b> in <b>{phaseName}</b> for the project <b>{project?.Description} ({project?.OSIE_PN})</b> for your approval.</p>");
                    body.AppendLine($"<p>Submitted sections:</p>");
                    body.AppendLine("<ul>");
                    foreach (var s in sections)
                    {
                        body.AppendLine($"<li>{s.SectionName}</li>");
                    }
                    body.AppendLine("</ul>");
                    body.AppendLine($"<p>Please log in to the dashboard to review the submission.</p>");
                    body.AppendLine($"<a href='{_baseUrl}/Manager/Index' style='display: inline-block; padding: 10px 15px; background-color: #007bff; color: white; text-decoration: none; border-radius: 5px;'>Login to Dashboard</a>");
                    await _emailService.SendEmailAsync(
                        to: approverEmails,
                        subject: subject,
                        body: body.ToString(),
                        cc: ccEmail
                    );
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send initial approval notification email for ProjectId {ProjectId}", projectId);
            }
            return Json(new { success = true, message = "Submitted to Program Manager successfully." });
        }
        [HttpPost("APQP/SubmitToAllDepartments")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> SubmitToAllDepartments(int projectId, string phaseName, List<int> managerIds, DateTime signOffDate)
        {
            var project = await _context.APQPProjects.FindAsync(projectId);
            if (project == null) return NotFound();
            string fullPhaseName = GetPhaseFullName(phaseName);
            var unapprovedSections = await _context.APQPSections
               .Where(s => s.ProjectId == projectId &&
                       s.PhaseName == fullPhaseName &&
                       s.TaskStatus != "N/A" &&
                       s.Status != "Approved")
               .Select(s => s.SectionName)
               .ToListAsync();
            if (unapprovedSections.Any())
            {
                string warningMessage = "Cannot release to departments. The following sections must be 'Approved' by Program Manager first:\n\n";
                foreach (var name in unapprovedSections)
                {
                    warningMessage += $"- {name}\n";
                }
                return Json(new { success = false, message = warningMessage });
            }
            if (managerIds == null || !managerIds.Any())
            {
                return Json(new { success = false, message = "You must select at least one manager to notify for sign-off." });
            }
            if (signOffDate == default)
            {
                return Json(new { success = false, message = "A valid Sign-Off Date is required." });
            }
            if (phaseName.Contains("Phase 1"))
            {
                project.IsPhase1ReleasedToAll = true;
                project.Phase1_SignOffDate = signOffDate;
            }
            else if (phaseName.Contains("Phase 2"))
            {
                project.IsPhase2ReleasedToAll = true;
                project.Phase2_SignOffDate = signOffDate;
            }
            else if (phaseName.Contains("Phase 3"))
            {
                project.IsPhase3ReleasedToAll = true;
                project.Phase3_SignOffDate = signOffDate;
            }
            _context.APQPProjects.Update(project);
            var existingApprovals = await _context.PhaseApprovals
                .Where(pa => pa.ProjectId == projectId && pa.PhaseName == fullPhaseName)
                .ToListAsync();
            var existingApproverIds = existingApprovals.Select(pa => pa.ApproverUserId).ToHashSet();
            var selectedManagerIds = managerIds.ToHashSet();
            var approvalsToAdd = new List<PhaseApproval>();
            var approvalsToUpdate = new List<PhaseApproval>();
            var approvalsToRemove = new List<PhaseApproval>();
            foreach (var managerId in selectedManagerIds)
            {
                if (!existingApproverIds.Contains(managerId))
                {
                    approvalsToAdd.Add(new PhaseApproval
                    {
                        ProjectId = projectId,
                        PhaseName = fullPhaseName,
                        ApproverUserId = managerId,
                        ApprovalDate = null,
                        SignaturePath = null
                    });
                }
                else
                {
                    var existingApproval = existingApprovals.First(pa => pa.ApproverUserId == managerId);
                    if (existingApproval.SignaturePath != null)
                    {
                        existingApproval.ApprovalDate = signOffDate;
                        approvalsToUpdate.Add(existingApproval);
                    }
                }
            }
            foreach (var existingApproval in existingApprovals)
            {
                if (!selectedManagerIds.Contains(existingApproval.ApproverUserId))
                {
                    if (existingApproval.SignaturePath == null)
                    {
                        approvalsToRemove.Add(existingApproval);
                    }
                }
            }
            if (approvalsToAdd.Any()) _context.PhaseApprovals.AddRange(approvalsToAdd);
            if (approvalsToUpdate.Any()) _context.PhaseApprovals.UpdateRange(approvalsToUpdate);
            if (approvalsToRemove.Any()) _context.PhaseApprovals.RemoveRange(approvalsToRemove);
            await _context.SaveChangesAsync();
            try
            {
                var selectedManagers = await _context.Users
                    .Where(u => managerIds.Contains(u.UserId))
                    .ToListAsync();
                var emailList = selectedManagers.Select(u => u.Email).Where(e => !string.IsNullOrEmpty(e)).ToList();
                if (emailList.Any())
                {
                    string subject = $"[APQP Action Required] Sign-Off Request: {project.OSIE_PN} - {fullPhaseName}";
                    string body = $"<p>The Program Manager has approved all sections for <b>{fullPhaseName}</b>.</p>" +
                                  $"<p>This phase has now been released by Staff for final Sign-Off.</p>" +
                                  $"<p>Please login to the dashboard and provide your <b>Manual Sign-Off</b> to complete this phase.</p>" +
                                  $"<a href='{_baseUrl}/Manager/Index' style='display: inline-block; padding: 10px 15px; background-color: #007bff; color: white; text-decoration: none; border-radius: 5px;'>Login to Dashboard</a>";
                    await _emailService.SendEmailAsync(emailList, subject, body);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error sending emails in SubmitToAllDepartments");
            }
            return Json(new { success = true, message = $"Phase released successfully. Notified {managerIds.Count} manager(s) for sign-off." });
        }
        [HttpPost("APQP/AddCustomSection")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> AddCustomSection(int projectId, string phaseName, string sectionName)
        {
            if (string.IsNullOrWhiteSpace(sectionName))
            {
                return Json(new { success = false, message = "Nama section tidak boleh kosong." });
            }
            var fullPhaseName = GetPhaseFullName(phaseName);
            var newSection = new APQPSection
            {
                ProjectId = projectId,
                PhaseName = fullPhaseName,
                SectionName = sectionName.Trim(),
                Status = "Pending",
                TaskStatus = "Open",
                IsDefault = false
            };
            _context.APQPSections.Add(newSection);
            await _context.SaveChangesAsync();
            return Json(new
            {
                success = true,
                sectionId = newSection.SectionId,
                sectionName = newSection.SectionName
            });
        }
        [HttpPost("APQP/EditCustomSection")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> EditCustomSection(int sectionId, string newSectionName)
        {
            if (string.IsNullOrWhiteSpace(newSectionName))
            {
                return Json(new { success = false, message = "Section name cannot be empty." });
            }
            var section = await _context.APQPSections.FindAsync(sectionId);
            if (section == null)
            {
                return NotFound(new { success = false, message = "Section not found." });
            }
            if (section.IsDefault)
            {
                return Json(new { success = false, message = "Default sections cannot be edited." });
            }
            if (!string.IsNullOrEmpty(section.UploadedFilePath))
            {
                return Json(new { success = false, message = "Cannot edit section name after files have been uploaded. Please delete all files from this section first." });
            }
            var newNameTrimmed = newSectionName.Trim();
            bool isDuplicate = await _context.APQPSections.AnyAsync(s =>
                s.ProjectId == section.ProjectId &&
                s.PhaseName == section.PhaseName &&
                s.SectionName == newNameTrimmed &&
                s.SectionId != sectionId);
            if (isDuplicate)
            {
                return Json(new { success = false, message = "A section with this name already exists in this phase." });
            }
            section.SectionName = newNameTrimmed;
            _context.APQPSections.Update(section);
            await _context.SaveChangesAsync();
            return Json(new { success = true, newName = section.SectionName });
        }
        [HttpPost("APQP/DeleteCustomSection")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> DeleteCustomSection(int sectionId)
        {
            var section = await _context.APQPSections.FindAsync(sectionId);
            if (section == null)
            {
                return NotFound(new { success = false, message = "Section not found." });
            }
            if (section.IsDefault)
            {
                return Json(new { success = false, message = "Default sections cannot be deleted." });
            }
            try
            {
                if (!string.IsNullOrEmpty(section.UploadedFilePath))
                {
                    bool isJson = section.UploadedFilePath.Trim().StartsWith("[");
                    IEnumerable<string> filesToDelete;
                    if (isJson)
                    {
                        var fileList = JsonSerializer.Deserialize<List<UploadedFileViewModel>>(section.UploadedFilePath) ?? new List<UploadedFileViewModel>();
                        filesToDelete = fileList.Select(f => f.FtpPath);
                    }
                    else
                    {
                        filesToDelete = section.UploadedFilePath.Split(';', StringSplitOptions.RemoveEmptyEntries);
                    }
                    foreach (var ftpPath in filesToDelete)
                    {
                        try
                        {
                            await _ftpService.DeleteFileAsync(ftpPath);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogWarning(ex, "Failed to delete file {FtpPath} during section {SectionId} delete.", ftpPath, sectionId);
                        }
                    }
                }
                _context.APQPSections.Remove(section);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Section deleted successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting section {SectionId}", sectionId);
                return Json(new { success = false, message = $"An error occurred: {ex.Message}" });
            }
        }
        private string GetPhaseFullName(int phaseNumber)
        {
            return phaseNumber switch
            {
                1 => "Plan and Define",
                2 => "Process Design & Dev",
                3 => "Process Validation",
                _ => null
            };
        }
        private string GetPhaseFullName(string phaseName)
        {
            if (phaseName.Contains("Phase 1") || phaseName == "Phase 1 (Plan and Define)")
            {
                return "Phase 1 (Plan and Define)";
            }
            if (phaseName.Contains("Phase 2") || phaseName == "Phase 2 (Process Design & Dev)")
            {
                return "Phase 2 (Process Design & Dev)";
            }
            if (phaseName.Contains("Phase 3") || phaseName == "Phase 3 (Process Validation)")
            {
                return "Phase 3 (Process Validation)";
            }
            return phaseName;
        }
        private List<string> GetSectionsForPhase(string phaseName)
        {
            if (phaseName == "Phase 1 (Plan and Define)")
            {
                return new List<string> {
                    "Voice of Customer",
                    "Assumptions",
                  "OSIE System BOM",
                  "Preliminary listing of Product Characters",
                  "Lesson Learnt from Similar products",
                  "Feasibility Study include Risk Analysis",
                  "BOM",
                  "Assembly drawing",
                  "PCB Gerber File",
                  "Schematics",
                "Conclusion",
                "Sub-Sections (Manpower, Machine, etc)"
                };
            }
            if (phaseName == "Phase 2 (Process Design & Dev)")
            {
                return new List<string> {
                  "Floor plan layout",
                  "PFC/ PCP/ PFMEA",
                  "Process instruction",
                  "MSA Plan",
                  "Capacity Study Plan",
                  "Packaging Requirements",
                  "Build Readiness",
                "Conclusion"
                };
            }
            if (phaseName == "Phase 3 (Process Validation)")
            {
                return new List<string> {
                  "Build Details",
                  "MSA Evaluation",
                  "Process Capability Study",
                  "Material Flow",
                  "Build Report/PPAP",
                  "Customer Feedback",
                  "Production CP/PFMEA & Process Instructions",
                  "Product Quality Planning Summary and Sign Off",
                  "PSW Approval/Customer Approval",
                  "Validation Sign off checklist",
                  "Hand Over checklist NPI to Mass-Production",
                "Conclusion"
                };
            }
            return new List<string>();
        }
        [HttpPost("APQP/UpdateProjectLifeCycleStatus")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> UpdateProjectLifeCycleStatus(int projectId, string statusType, string statusValue)
        {
            var project = await _context.APQPProjects.FindAsync(projectId);
            if (project == null) return NotFound();
            if (statusValue != "Yes" && statusValue != "No")
            {
                return Json(new { success = false, message = "Invalid status value." });
            }
            if (statusType == "MassPro")
            {
                project.MassPro_Status = statusValue;
            }
            else if (statusType == "EOL")
            {
                project.EOL_Status = statusValue;
            }
            else
            {
                return Json(new { success = false, message = "Invalid status type." });
            }
            await _context.SaveChangesAsync();
            return Json(new { success = true });
        }
        [HttpPost("APQP/UpdateProjectRemarks")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> UpdateProjectRemarks(int projectId, string remarks)
        {
            var project = await _context.APQPProjects.FindAsync(projectId);
            if (project == null)
            {
                return NotFound();
            }
            try
            {
                project.Remarks = remarks;
                _context.APQPProjects.Update(project);
                await _context.SaveChangesAsync();
                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating project remarks");
                return Json(new { success = false, message = ex.Message });
            }
        }
        [HttpPost("APQP/ToggleHomeVisibility")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> ToggleHomeVisibility(int projectId)
        {
            var project = await _context.APQPProjects.FindAsync(projectId);
            if (project == null)
            {
                return NotFound();
            }
            try
            {
                project.IsVisibleOnHome = !project.IsVisibleOnHome;
                _context.APQPProjects.Update(project);
                await _context.SaveChangesAsync();
                return Json(new { success = true, isVisible = project.IsVisibleOnHome });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error toggling project visibility");
                return Json(new { success = false, message = ex.Message });
            }
        }
        [Authorize(Roles = "Staff")]
        [HttpGet("APQP/EditProject")]
        public async Task<IActionResult> EditProject(int id)
        {
            if (id == 0) return NotFound();
            var project = await _context.APQPProjects
                .Include(p => p.Customer)
                .FirstOrDefaultAsync(p => p.ProjectId == id);
            if (project == null) return NotFound();
            var model = new CreateAPQPViewModel
            {
                CustomerName = project.Customer.CustomerName,
                OSIE_PN = project.OSIE_PN,
                Customer_PN = project.Customer_PN,
                Description = project.Description
            };
            ViewBag.ProjectId = id;
            return View(model);
        }
        [Authorize(Roles = "Staff")]
        [HttpPost("APQP/EditProject")]
        public async Task<IActionResult> EditProject(int id, CreateAPQPViewModel model)
        {
            if (!ModelState.IsValid) return View(model);
            var project = await _context.APQPProjects.FindAsync(id);
            if (project == null) return NotFound();
            project.OSIE_PN = model.OSIE_PN;
            project.Customer_PN = model.Customer_PN;
            project.Description = model.Description;
            var customerName = model.CustomerName.Trim();
            var existingCustomer = await _context.Customers
                .FirstOrDefaultAsync(c => c.CustomerName.ToLower() == customerName.ToLower());
            if (existingCustomer != null)
            {
                project.CustomerId = existingCustomer.CustomerId;
            }
            else
            {
                var newCustomer = new Customer { CustomerName = customerName };
                _context.Customers.Add(newCustomer);
                await _context.SaveChangesAsync();
                project.CustomerId = newCustomer.CustomerId;
            }
            _context.APQPProjects.Update(project);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index", "Home");
        }
        [Authorize(Roles = "Staff")]
        [HttpPost("APQP/DeleteProject")]
        public async Task<IActionResult> DeleteProject(int id)
        {
            var project = await _context.APQPProjects.FindAsync(id);
            if (project == null) return Json(new { success = false, message = "Project not found." });
            try
            {
                _context.APQPProjects.Remove(project);
                await _context.SaveChangesAsync();
                return Json(new { success = true, message = "Project deleted successfully." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting project {Id}", id);
                return Json(new { success = false, message = "Error deleting project. Ensure all related data handles allow deletion." });
            }
        }
        [HttpPost("APQP/EditFileRemarks")]
        [Authorize(Roles = "Staff")]
        public async Task<IActionResult> EditFileRemarks(int sectionId, string ftpPath, string remarks)
        {
            var section = await _context.APQPSections.FindAsync(sectionId);
            if (section == null) return Json(new { success = false, message = "Section not found." });
            string uploadedFilePath = section.UploadedFilePath?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(uploadedFilePath))
            {
                return Json(new { success = false, message = "No files in section." });
            }
            try
            {
                bool looksLikeJson = uploadedFilePath.StartsWith("[");
                List<UploadedFileViewModel> fileList;
                if (looksLikeJson)
                {
                    fileList = JsonSerializer.Deserialize<List<UploadedFileViewModel>>(uploadedFilePath) ?? new List<UploadedFileViewModel>();
                }
                else
                {
                    fileList = uploadedFilePath
                        .Split(';', StringSplitOptions.RemoveEmptyEntries)
                        .Select(file => new UploadedFileViewModel
                        {
                            FileName = Path.GetFileName(file),
                            FtpPath = file,
                            Remarks = $"File lama (Migrasi)",
                        }).ToList();
                }
                var fileToUpdate = fileList.FirstOrDefault(f => f.FtpPath.Equals(ftpPath, StringComparison.OrdinalIgnoreCase));
                if (fileToUpdate != null)
                {
                    fileToUpdate.Remarks = remarks;
                    section.UploadedFilePath = JsonSerializer.Serialize(fileList);
                    _context.APQPSections.Update(section);
                    await _context.SaveChangesAsync();
                    return Json(new { success = true, message = "File remarks updated successfully." });
                }
                else
                {
                    return Json(new { success = false, message = "File not found in section list." });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating file remarks for section {SectionId}", sectionId);
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }
        private string GetStatusClass(string status)
        {
            if (string.IsNullOrEmpty(status)) return "bg-light-subtle text-muted border border-light-subtle";
            switch (status.ToLower())
            {
                case "uploaded": return "bg-primary-subtle text-primary-emphasis border border-primary-subtle";
                case "submitted": return "bg-warning-subtle text-warning-emphasis border border-warning-subtle";
                case "approved": return "bg-success-subtle text-success-emphasis border border-success-subtle";
                case "rejected": return "bg-danger-subtle text-danger-emphasis border border-danger-subtle";
                case "pending": default: return "bg-light-subtle text-muted border border-light-subtle";
            }
        }
        private SectionViewModel MapSectionToViewModel(APQPSection dbSection, bool isPageEditable, string projectId, string phaseName, IUrlHelper url)
        {
            if (dbSection == null) return null;
            var (displayStatus, displayClass) = CalculateDisplayStatus(dbSection.Status, dbSection.TaskStatus);
            var files = new List<UploadedFileViewModel>();
            string uploadedFilePath = dbSection.UploadedFilePath?.Trim() ?? string.Empty;
            if (!string.IsNullOrEmpty(uploadedFilePath))
            {
                bool looksLikeJson = uploadedFilePath.StartsWith("[");
                if (looksLikeJson)
                {
                    try
                    {
                        files = JsonSerializer.Deserialize<List<UploadedFileViewModel>>(uploadedFilePath) ?? new List<UploadedFileViewModel>();
                    }
                    catch (JsonException ex)
                    {
                        _logger.LogWarning(ex, "JSON parsing failed for Section {Id}. Falling back to semicolon logic.", dbSection.SectionId);
                        files = ParseSemicolonFallback(uploadedFilePath);
                    }
                }
                else
                {
                    files = ParseSemicolonFallback(uploadedFilePath);
                }
            }
        FallbackToSemicolon:;
            if (files.Count == 0 && !string.IsNullOrEmpty(uploadedFilePath) && !uploadedFilePath.StartsWith("["))
            {
                files = uploadedFilePath
                    .Split(';', StringSplitOptions.RemoveEmptyEntries)
                    .Select(file => new UploadedFileViewModel
                    {
                        FileName = System.IO.Path.GetFileName(file),
                        FtpPath = file,
                        Remarks = $"File lama (Migrasi)",
                    }).ToList();
            }
            files.ForEach(file => file.DownloadUrl = url.Action("DownloadFile", "APQP", new { ftpPath = file.FtpPath }));
            return new SectionViewModel
            {
                SectionId = dbSection.SectionId,
                SectionName = dbSection.SectionName,
                IsDefault = dbSection.IsDefault,
                IsEditable = isPageEditable,
                ProjectId = projectId,
                PhaseName = phaseName,
                DisplayStatus = displayStatus,
                StatusClass = displayClass,
                ApprovalStatus = dbSection.Status ?? "Pending",
                TaskStatus = dbSection.TaskStatus,
                DueDate = dbSection.DueDate?.ToString("yyyy-MM-dd"),
                RejectionComments = dbSection.RejectionComments,
                Remarks = dbSection.Remarks,
                UploadedFiles = files
            };
        }
        private List<UploadedFileViewModel> ParseSemicolonFallback(string uploadedFilePath)
        {
            return uploadedFilePath
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(file => new UploadedFileViewModel
                {
                    FileName = Path.GetFileName(file),
                    FtpPath = file,
                    Remarks = $"File lama (Migrasi)",
                }).ToList();
        }
        private (string DisplayStatus, string StatusClass) CalculateDisplayStatus(string status, string taskStatus)
        {
            string displayStatus = status ?? "Pending";
            string displayClass = GetStatusClass(status);
            if (taskStatus == "Closed" && (status == "Pending" || string.IsNullOrEmpty(status)))
            {
                displayStatus = "Closed";
                displayClass = "bg-success-subtle text-success-emphasis border border-success-subtle";
            }
            else if (taskStatus == "N/A")
            {
                displayStatus = "N/A";
                displayClass = "bg-secondary-subtle text-secondary-emphasis border border-secondary-subtle";
            }
            return (displayStatus, displayClass);
        }
    }
}
