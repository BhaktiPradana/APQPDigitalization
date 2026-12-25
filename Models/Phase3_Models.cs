using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace APQPDashboard.Models
{
    public class Phase3_BuildDetail
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey("Project")]
        public int ProjectId { get; set; }
        public virtual APQPProject Project { get; set; } = null!;
        public int? PPAPBuildQty { get; set; }
        public int? QtyBuild { get; set; }
        public int? QtyShipment { get; set; }
        public virtual ICollection<Phase3_BuildStage> BuildStages { get; set; } = new List<Phase3_BuildStage>();
        public virtual ICollection<Phase3_Shipment> Shipments { get; set; } = new List<Phase3_Shipment>();
    }
    public class Phase3_BuildStage
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey("BuildDetail")]
        public int BuildDetailId { get; set; }
        public virtual Phase3_BuildDetail BuildDetail { get; set; } = null!;
        public DateTime BuildDate { get; set; }
    }
    public class Phase3_Shipment
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey("BuildDetail")]
        public int BuildDetailId { get; set; }
        public virtual Phase3_BuildDetail BuildDetail { get; set; } = null!;
        public DateTime ShipmentDate { get; set; }
    }
    public class Phase3_Conclusion
    {
        [Key]
        public int Id { get; set; }
        [ForeignKey("Project")]
        public int ProjectId { get; set; }
        public virtual APQPProject Project { get; set; } = null!;
        public string? ConclusionText { get; set; }
    }
}
