namespace APQPDashboard.Models.ViewModels
{

    public class SectionViewModel
    {
        public int SectionId { get; set; }
        public string SectionName { get; set; }
        public string Letter { get; set; }
        public bool IsDefault { get; set; }
        public bool IsEditable { get; set; }
        public string ProjectId { get; set; }
        public string PhaseName { get; set; }

        public string DisplayStatus { get; set; }
        public string StatusClass { get; set; }
        public string ApprovalStatus { get; set; }
        public string TaskStatus { get; set; }
        public string? DueDate { get; set; }
        public string? RejectionComments { get; set; }
        public string? Remarks { get; set; }
        public List<UploadedFileViewModel> UploadedFiles { get; set; } = new List<UploadedFileViewModel>();
        public bool IsParentSection { get; set; } = false;
        public List<SectionViewModel> SubSections { get; set; } = new List<SectionViewModel>();
    }

    public class UploadedFileViewModel
    {
        public string FileName { get; set; }
        public string DownloadUrl { get; set; }
        public string FtpPath { get; set; }
        public string? Remarks { get; set; }
    }
}
