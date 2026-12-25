using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace APQPDashboard.Models
{
    public class Phase1_ItemRemark
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public int ProjectId { get; set; }
        [ForeignKey("ProjectId")]
        public virtual APQPProject Project { get; set; }
        [Required]
        public string ItemName { get; set; }
        public string? Remarks { get; set; }
        public bool IsDefault { get; set; }
    }
}
