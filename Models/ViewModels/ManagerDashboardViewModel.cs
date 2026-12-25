using APQPDashboard.Models;

namespace APQPDashboard.ViewModels
{
    public class SignOffTarget
    {
        public int ProjectId { get; set; }
        public string PhaseName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
    }
    public class ManagerDashboardViewModel
    {
        public List<ApprovalRequest> Phase1Approvals { get; set; } = new List<ApprovalRequest>();
        public List<ApprovalRequest> Phase2Approvals { get; set; } = new List<ApprovalRequest>();
        public List<ApprovalRequest> Phase3Approvals { get; set; } = new List<ApprovalRequest>();
        public List<SignOffTarget> SignOffTargets { get; set; } = new List<SignOffTarget>();
    }
}
