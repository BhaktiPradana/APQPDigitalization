using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using static APQPDashboard.Models.Role;
namespace APQPDashboard.Models
{
    public class APQPSection
    {
        [Key]
        public int SectionId { get; set; }
        public int ProjectId { get; set; }
        [ForeignKey("ProjectId")]
        public virtual APQPProject Project { get; set; } = null!;
        [Required]
        public string PhaseName { get; set; } = string.Empty;
        [Required]
        public string SectionName { get; set; } = string.Empty;
        [Required]
        public string Status { get; set; } = string.Empty;
        [Required]
        [Display(Name = "Task Status")]
        public string TaskStatus { get; set; } = "Open";
        [Display(Name = "Due Date")]
        public DateTime? DueDate { get; set; }
        public string? UploadedFilePath { get; set; }
        public string? Remarks { get; set; }
        public string? RejectionComments { get; set; }
        public bool IsDefault { get; set; } = false;
        public virtual ICollection<ApprovalRequest> ApprovalRequests { get; set; } = new List<ApprovalRequest>();
    }
}
