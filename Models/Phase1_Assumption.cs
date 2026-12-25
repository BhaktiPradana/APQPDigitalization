using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace APQPDashboard.Models
{
    public class Phase1_Assumption
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public int ProjectId { get; set; }
        [ForeignKey("ProjectId")]
        public virtual APQPProject Project { get; set; }
        [Required]
        public string AssumptionText { get; set; }
    }
}
