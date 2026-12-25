using APQPDashboard.Data;
using APQPDashboard.Models;
using APQPDashboard.Models.ViewModels;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using iTextSharp.text;
using iTextSharp.text.pdf;
using iTextSharp.tool.xml;
using System.Globalization;
using Microsoft.AspNetCore.Hosting;

namespace APQPDashboard.Services
{
    public class PdfService : IPdfService
    {
        private readonly AppDbContext _context;
        private readonly string _baseUrl;
        private readonly IWebHostEnvironment _env;

        public PdfService(AppDbContext context, IConfiguration configuration, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
            _baseUrl = configuration.GetValue<string>("ApplicationSettings:BaseUrl") ?? "https://localhost:5001";
        }

        public async Task<byte[]> GenerateProjectSummaryPdfAsync(int projectId)
        {
            var project = await _context.APQPProjects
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
                .FirstOrDefaultAsync(p => p.ProjectId == projectId);

            if (project == null) return null;

            var allSections = await _context.APQPSections
                .Where(s => s.ProjectId == projectId)
                .OrderBy(s => s.PhaseName).ThenBy(s => s.SectionId)
                .ToListAsync();

            var allPhaseData = new Dictionary<string, List<APQPSection>>();
            foreach (var section in allSections)
            {
                if (!allPhaseData.ContainsKey(section.PhaseName))
                    allPhaseData.Add(section.PhaseName, new List<APQPSection>());

                allPhaseData[section.PhaseName].Add(section);
            }
            string fontPathBold = Path.Combine(_env.WebRootPath, "fonts", "LSANSD.TTF");
            string fontPathReg = Path.Combine(_env.WebRootPath, "fonts", "LSANS.TTF");
            FontFactory.Register(fontPathBold, "LucidSansDemibold");
            FontFactory.Register(fontPathReg, "LucidSansRegular");

            var htmlContent = BuildHtml(project, allPhaseData);

            using (var memoryStream = new MemoryStream())
            {
                using (var document = new Document(PageSize.A4.Rotate(), 40, 40, 60, 60))
                {
                    PdfWriter writer = PdfWriter.GetInstance(document, memoryStream);
                    writer.PageEvent = new PdfHeaderFooterEventHelper(_env);
                    document.Open();
                    using (var sr = new StringReader(htmlContent))
                    {
                        XMLWorkerHelper.GetInstance().ParseXHtml(writer, document, sr);
                    }
                    document.Close();
                }
                return memoryStream.ToArray();
            }
        }
        private class PdfHeaderFooterEventHelper : PdfPageEventHelper
        {
            private readonly IWebHostEnvironment _env;
            public PdfHeaderFooterEventHelper(IWebHostEnvironment env) => _env = env;
            public override void OnEndPage(PdfWriter writer, Document document)
            {
                if (writer.PageNumber == 1)
                {
                    PdfContentByte canvas = writer.DirectContentUnder;
                    string bgPath = Path.Combine(_env.WebRootPath, "images", "background1.png");
                    if (File.Exists(bgPath))
                    {
                        Image bg = Image.GetInstance(bgPath);
                        bg.SetAbsolutePosition(0, 0);
                        bg.ScaleAbsolute(document.PageSize.Width, document.PageSize.Height);
                        canvas.AddImage(bg);
                    }
                    string logoPath = Path.Combine(_env.WebRootPath, "images", "background2.png");
                    if (File.Exists(logoPath))
                    {
                        Image logo = Image.GetInstance(logoPath);
                        logo.ScaleToFit(140f, 70f);
                        logo.SetAbsolutePosition(30, document.PageSize.Height - 60);
                        writer.DirectContent.AddImage(logo);
                    }
                    string fontPathFooter = Path.Combine(_env.WebRootPath, "fonts", "LSANS.TTF");
                    BaseFont bfFooter = BaseFont.CreateFont(fontPathFooter, BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
                    PdfContentByte cb = writer.DirectContent;
                    cb.BeginText();
                    cb.SetFontAndSize(bfFooter, 9);
                    cb.SetColorFill(BaseColor.WHITE);
                    string footerText = "APQP Digitalization | Quality Engineering System";
                    cb.ShowTextAligned(PdfContentByte.ALIGN_RIGHT, footerText, document.PageSize.Width - 30, 25, 0);
                    cb.EndText();
                }
            }
        }
        private string BuildHtml(APQPProject project, Dictionary<string, List<APQPSection>> allPhaseData)
        {
            var htmlContent = new StringBuilder();
            htmlContent.AppendLine("<!DOCTYPE html><html><head>");
            htmlContent.AppendLine("<meta charset='utf-8'/>");
            htmlContent.AppendLine("<style>");
            htmlContent.AppendLine("body { font-family: 'LucidSansRegular', Arial; font-size: 10pt; color: #333; }");
            htmlContent.AppendLine("h1 { font-family: 'LucidSansDemibold'; color: #FFFFFF; font-size: 28pt; margin-top: 120px; text-align: center; }");
            htmlContent.AppendLine(".subtitle { font-family: 'LucidSansRegular'; color: #FFFFFF; font-size: 14pt; text-align: center; margin-top: 10px; }");
            htmlContent.AppendLine("h2 { font-family: 'LucidSansDemibold'; color: #004d99; border-bottom: 2px solid #004d99; padding-bottom: 5px; margin-top: 30px; }");
            htmlContent.AppendLine("h3 { color: #0056b3; font-size: 11pt; background: #f4f4f4; padding: 5px; border-left: 5px solid #0056b3; margin-top: 15px; }");
            htmlContent.AppendLine("table { width: 100%; border-collapse: collapse; margin-bottom: 15px; table-layout: fixed; }");
            htmlContent.AppendLine("th { background-color: #004d99; color: white; border: 1px solid #003366; padding: 8px; text-align: left; }");
            htmlContent.AppendLine("td { border: 1px solid #ccc; padding: 6px; vertical-align: top; word-wrap: break-word; }");
            htmlContent.AppendLine(".signature { height: 60px; max-width: 120px; }");
            htmlContent.AppendLine(".page-break { page-break-before: always; }");
            htmlContent.AppendLine("</style>");
            htmlContent.AppendLine("</head><body>");
            htmlContent.AppendLine("<div style='text-align: center; width: 100%;'>");
            htmlContent.AppendLine($"<h1>APQP PROJECT SUMMARY</h1>");
            htmlContent.AppendLine($"<div class='subtitle'>{project.Customer?.CustomerName} | {project.Customer_PN} | {project.Description}</div>");
            htmlContent.AppendLine("<div style='margin-top: 100px; color: #FFFFFF; font-size: 12pt;'>");
            htmlContent.AppendLine($"<p>OSIE P/N: {project.OSIE_PN}</p>");
            htmlContent.AppendLine($"<p>Overall Status: <strong>{project.OverallStatus ?? "N/A"}</strong></p>");
            htmlContent.AppendLine("</div>");
            htmlContent.AppendLine("</div>");
            htmlContent.AppendLine("<div class='page-break'></div>");
            var orderedPhases = new[] {
                "Phase 1 (Plan and Define)",
                "Phase 2 (Process Design & Dev)",
                "Phase 3 (Process Validation)"
            };
            foreach (var phaseName in orderedPhases)
            {
                htmlContent.AppendLine("<div class='phase-box'>");
                htmlContent.AppendLine($"<h2>{phaseName}</h2>");
                string phaseStatus = phaseName switch
                {
                    "Phase 1 (Plan and Define)" => project.Phase1_Status,
                    "Phase 2 (Process Design & Dev)" => project.Phase2_Status,
                    "Phase 3 (Process Validation)" => project.Phase3_Status,
                    _ => "N/A"
                };
                htmlContent.AppendLine($"<p style='margin-bottom: 20px;'><strong>Status:</strong> {phaseStatus}</p>");

                if (allPhaseData.ContainsKey(phaseName))
                {
                    foreach (var section in allPhaseData[phaseName])
                    {
                        htmlContent.AppendLine($"<h3>{section.SectionName}</h3>");
                        htmlContent.AppendLine("<div style='margin-left: 10px;'>");
                        htmlContent.AppendLine($"<p><strong>Section Status:</strong> {section.Status ?? "Pending"} | <strong>Task:</strong> {section.TaskStatus ?? "N/A"}</p>");

                        htmlContent.AppendLine(GenerateCustomDataHtml(project, section));

                        var files = GetUploadedFilesFromPath(section.UploadedFilePath);
                        if (files.Any())
                        {
                            htmlContent.AppendLine("<p style='font-size: 8pt;'>Attachments: " + string.Join(", ", files.Select(f => f.FileName)) + "</p>");
                        }
                        htmlContent.AppendLine("</div>");
                    }
                }
                htmlContent.AppendLine(GenerateSignOffMatrixHtml(project, phaseName, _baseUrl));
                htmlContent.AppendLine("</div>");
            }
            htmlContent.AppendLine("</body></html>");
            return htmlContent.ToString();
        }

        private List<UploadedFileViewModel> GetUploadedFilesFromPath(string uploadedFilePath)
        {
            uploadedFilePath = uploadedFilePath?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(uploadedFilePath)) return new List<UploadedFileViewModel>();

            if (uploadedFilePath.StartsWith("["))
            {
                try
                {
                    return JsonSerializer.Deserialize<List<UploadedFileViewModel>>(uploadedFilePath) ?? new List<UploadedFileViewModel>();
                }
                catch { return ParseSemicolonFallback(uploadedFilePath); }
            }
            return ParseSemicolonFallback(uploadedFilePath);
        }

        private List<UploadedFileViewModel> ParseSemicolonFallback(string uploadedFilePath)
        {
            return (uploadedFilePath ?? "")
                .Split(';', StringSplitOptions.RemoveEmptyEntries)
                .Select(file => new UploadedFileViewModel
                {
                    FileName = System.IO.Path.GetFileName(file),
                    FtpPath = file,
                    Remarks = "File lama (Migrasi)"
                }).ToList();
        }

        private string GenerateCustomDataHtml(APQPProject project, APQPSection section)
        {
            var html = new StringBuilder();
            if (section.PhaseName == "Phase 1 (Plan and Define)")
            {
                if (section.SectionName == "Voice of Customer" && project.Phase1_VoiceOfCustomer != null)
                {
                    var voc = project.Phase1_VoiceOfCustomer;
                    html.AppendLine("<h5>Voice of Customer Data</h5>");
                    html.AppendLine("<table>");
                    html.AppendLine($"<tr><th>Release of Documents Date</th><td>{voc.ReleaseOfDocumentsDate?.ToShortDateString()}</td></tr>");
                    html.AppendLine($"<tr><th>Project Kick Off Date</th><td>{voc.ProjectKickOffDate?.ToShortDateString()}</td></tr>");
                    html.AppendLine($"<tr><th>Qty to Build</th><td>{voc.QtyToBuild}</td></tr>");
                    if (voc.BuildSchedules != null && voc.BuildSchedules.Any())
                    {
                        html.AppendLine("<tr><th>Build Schedules</th><td><ul>");
                        foreach (var bs in voc.BuildSchedules)
                        {
                            html.AppendLine($"<li>{bs.BuildName} ({bs.QtyBuild} units) on {bs.BuildDate?.ToShortDateString()}</li>");
                        }
                        html.AppendLine("</ul></td></tr>");
                    }
                    if (voc.ShipmentSchedules != null && voc.ShipmentSchedules.Any())
                    {
                        html.AppendLine("<tr><th>Shipment Schedules</th><td><ul>");
                        foreach (var ss in voc.ShipmentSchedules)
                        {
                            html.AppendLine($"<li>{ss.QtyShipment} units on {ss.ShipmentDate?.ToShortDateString()} (Remarks: {ss.Remarks ?? "N/A"})</li>");
                        }
                        html.AppendLine("</ul></td></tr>");
                    }
                    html.AppendLine("</table>");
                }
                else if (section.SectionName == "Assumptions" && project.Phase1_Assumptions != null && project.Phase1_Assumptions.Any())
                {
                    html.AppendLine("<h5>Assumptions List</h5><ol>");
                    foreach (var assumption in project.Phase1_Assumptions)
                    {
                        html.AppendLine($"<li>{assumption.AssumptionText}</li>");
                    }
                    html.AppendLine("</ol>");
                }
                else if (section.SectionName.Contains("Conclusion") && project.Phase1_Conclusion != null)
                {
                    html.AppendLine("<h5>Conclusion Text</h5>");
                    html.AppendLine($"<p>{project.Phase1_Conclusion.ConclusionText}</p>");
                }
                else if (section.SectionName == "Sub-Sections (Manpower, Machine, etc)" && project.Phase1_ItemRemarks != null && project.Phase1_ItemRemarks.Any())
                {
                    html.AppendLine("<h5>5M Item Remarks</h5><table>");
                    html.AppendLine("<tr><th>Item</th><th>Remarks</th></tr>");
                    foreach (var item in project.Phase1_ItemRemarks.OrderBy(i => i.IsDefault ? 0 : 1).ThenBy(i => i.ItemName))
                    {
                        html.AppendLine($"<tr><td>{item.ItemName}</td><td>{item.Remarks}</td></tr>");
                    }
                    html.AppendLine("</table>");
                }
            }
            else if (section.PhaseName == "Phase 2 (Process Design & Dev)")
            {
                if (section.SectionName.Contains("Conclusion") && project.Phase2_Conclusion != null)
                {
                    html.AppendLine("<h5>Conclusion Text</h5>");
                    html.AppendLine($"<p>{project.Phase2_Conclusion.ConclusionText}</p>");
                }
            }
            else if (section.PhaseName == "Phase 3 (Process Validation)")
            {
                if (section.SectionName == "Build Details" && project.Phase3_BuildDetail != null)
                {
                    var bd = project.Phase3_BuildDetail;
                    html.AppendLine("<h5>Build Details</h5>");
                    html.AppendLine("<table>");
                    html.AppendLine($"<tr><th>PPAP Build Qty</th><td>{bd.PPAPBuildQty}</td></tr>");
                    html.AppendLine($"<tr><th>Qty Build</th><td>{bd.QtyBuild}</td></tr>");
                    html.AppendLine($"<tr><th>Qty Shipment</th><td>{bd.QtyShipment}</td></tr>");
                    if (bd.BuildStages != null && bd.BuildStages.Any())
                    {
                        html.AppendLine("<tr><th>Build Stages</th><td><ul>");
                        foreach (var bs in bd.BuildStages)
                        {
                            html.AppendLine($"<li>{bs.BuildDate.ToShortDateString()}</li>");
                        }
                        html.AppendLine("</ul></td></tr>");
                    }
                    if (bd.Shipments != null && bd.Shipments.Any())
                    {
                        html.AppendLine("<tr><th>Shipment Dates</th><td><ul>");
                        foreach (var ss in bd.Shipments)
                        {
                            html.AppendLine($"<li>{ss.ShipmentDate.ToShortDateString()}</li>");
                        }
                        html.AppendLine("</ul></td></tr>");
                    }
                    html.AppendLine("</table>");
                }
                else if (section.SectionName.Contains("Conclusion") && project.Phase3_Conclusion != null)
                {
                    html.AppendLine("<h5>Conclusion Text</h5>");
                    html.AppendLine($"<p>{project.Phase3_Conclusion.ConclusionText}</p>");
                }
            }
            return html.ToString();
        }
        private string GenerateSignOffMatrixHtml(APQPProject project, string phaseName, string baseUrl)
        {
            var html = new StringBuilder();
            var currentPhaseApprovals = project.PhaseApprovals.Where(pa => pa.PhaseName == phaseName).ToList();
            html.AppendLine("<h4>APQP Team Sign-Off Matrix</h4>");
            if (currentPhaseApprovals.Any())
            {
                html.AppendLine("<table>");
                html.AppendLine("<thead><tr><th>Department</th><th>Name</th><th>Signature</th><th>Date</th></tr></thead>");
                html.AppendLine("<tbody>");
                foreach (var approval in currentPhaseApprovals.OrderBy(a => a.ApproverUser?.Department?.DepartmentName ?? "N/A"))
                {
                    string signaturePath = approval.SignaturePath;
                    string signatureUrl = signaturePath != null ? $"{baseUrl}{signaturePath.Replace("~/", "/")}" : null;
                    string signatureDisplay = approval.SignaturePath != null
                      ? $"<img src='{signatureUrl}' class='signature' alt='Signature'/>"
                      : "<span style='font-style: italic; color: #888;'>Pending / Not Signed</span>";
                    html.AppendLine($"<tr>");
                    html.AppendLine($"<td>{approval.ApproverUser?.Department?.DepartmentName ?? "N/A"}</td>");
                    html.AppendLine($"<td>{approval.ApproverUser?.Fullname ?? "User Not Found"}</td>");
                    html.AppendLine($"<td style='text-align: center; height: 70px;'>{signatureDisplay}</td>");
                    html.AppendLine($"<td>{approval.ApprovalDate?.ToString("dd MMM yyyy") ?? "N/A"}</td>");
                    html.AppendLine($"</tr>");
                }
                html.AppendLine("</tbody></table>");
            }
            else
            {
                html.AppendLine("<p>No sign-off records for this phase.</p>");
            }
            return html.ToString();
        }
    }
}
