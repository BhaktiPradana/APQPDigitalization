using Microsoft.AspNetCore.Mvc;

namespace APQPDashboard.Services
{
    public interface IPdfService
    {
        Task<byte[]> GenerateProjectSummaryPdfAsync(int projectId);
    }
}
