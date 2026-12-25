using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace APQPDashboard.Models
{
    public class Phase1_VoiceOfCustomer
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public int ProjectId { get; set; }
        [ForeignKey("ProjectId")]
        public virtual APQPProject Project { get; set; } = null!;
        public DateTime? ReleaseOfDocumentsDate { get; set; }
        public DateTime? ProjectKickOffDate { get; set; }
        public int? QtyToBuild { get; set; }
        public DateTime? ShipmentDate { get; set; }
        public int? QtyShipment { get; set; }
        public virtual ICollection<Phase1_BuildSchedule> BuildSchedules { get; set; } = new List<Phase1_BuildSchedule>();
        public virtual ICollection<Phase1_ShipmentSchedule> ShipmentSchedules { get; set; } = new List<Phase1_ShipmentSchedule>();
    }
    public class Phase1_BuildSchedule
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public int VoiceOfCustomerId { get; set; }
        [ForeignKey("VoiceOfCustomerId")]
        public virtual Phase1_VoiceOfCustomer VoiceOfCustomer { get; set; } = null!;
        public string BuildName { get; set; } = string.Empty;
        public DateTime? BuildDate { get; set; }
        public int? QtyBuild { get; set; }
    }
    public class Phase1_ShipmentSchedule
    {
        [Key]
        public int Id { get; set; }
        [Required]
        public int VoiceOfCustomerId { get; set; }
        [ForeignKey("VoiceOfCustomerId")]
        public virtual Phase1_VoiceOfCustomer VoiceOfCustomer { get; set; } = null!;
        public DateTime? ShipmentDate { get; set; }
        public int? QtyShipment { get; set; }
        public string? Remarks { get; set; }
    }
}
