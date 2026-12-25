using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace APQPDashboard.Models
{
    public class Phase2_Conclusion
    {
        [Key]
        public int Id { get; set; }
        public int ProjectId { get; set; }
        [ForeignKey("ProjectId")]
        public virtual APQPProject Project { get; set; } = null!;
        public string? ConclusionText { get; set; }
    }
}
