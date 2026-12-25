using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace APQPDashboard.Models
{
    public class PhaseApproval
    {
        [Key]
        public int PhaseApprovalId { get; set; }
        public int ProjectId { get; set; }
        [ForeignKey("ProjectId")]
        public virtual APQPProject Project { get; set; } = null!;
        [Required]
        public string PhaseName { get; set; } = string.Empty;
        public int ApproverUserId { get; set; }
        [ForeignKey("ApproverUserId")]
        public virtual User ApproverUser { get; set; } = null!;
        [Display(Name = "Approval Date")]
        public DateTime? ApprovalDate { get; set; }
        public string? SignaturePath { get; set; }
    }
}
