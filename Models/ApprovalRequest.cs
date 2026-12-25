using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace APQPDashboard.Models
{
    public class ApprovalRequest
    {
        [Key]
        public int ApprovalId { get; set; }
        public int SectionId { get; set; }
        [ForeignKey("SectionId")]
        public virtual APQPSection Section { get; set; } = null!;
        public int RequestorUserId { get; set; }
        [ForeignKey("RequestorUserId")]
        public virtual User RequestorUser { get; set; } = null!;
        public int ApproverUserId { get; set; }
        [ForeignKey("ApproverUserId")]
        public virtual User ApproverUser { get; set; } = null!;
        [Required]
        public string Status { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string? ApproverComments { get; set; }
    }
}
