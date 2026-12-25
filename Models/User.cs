using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace APQPDashboard.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; }
        public string Fullname { get; set; } = string.Empty;
        public string BadgeNumber { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int RoleId { get; set; }
        [ForeignKey("RoleId")]
        public virtual Role Role { get; set; } = null!;
        public int? DepartmentId { get; set; }
        [ForeignKey("DepartmentId")]
        public virtual Department? Department { get; set; }
        public string? SignaturePath { get; set; }
    }
    public class Role
    {
        [Key]
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public virtual ICollection<User> Users { get; set; } = new List<User>();
    }
    public class APQPProject
    {
        [Key]
        public int ProjectId { get; set; }
        public int CustomerId { get; set; }
        [ForeignKey("CustomerId")]
        public virtual Customer? Customer { get; set; }
        public string OSIE_PN { get; set; } = string.Empty;
        public string Customer_PN { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public virtual Phase1_VoiceOfCustomer? Phase1_VoiceOfCustomer { get; set; }
        public virtual Phase1_Conclusion? Phase1_Conclusion { get; set; }
        public virtual Phase2_Conclusion? Phase2_Conclusion { get; set; }
        public virtual Phase3_BuildDetail? Phase3_BuildDetail { get; set; }
        public virtual Phase3_Conclusion? Phase3_Conclusion { get; set; }
        public virtual ICollection<Phase1_Assumption> Phase1_Assumptions { get; set; } = new List<Phase1_Assumption>();
        public virtual ICollection<Phase1_ItemRemark> Phase1_ItemRemarks { get; set; } = new List<Phase1_ItemRemark>();
        public virtual ICollection<PhaseApproval> PhaseApprovals { get; set; } = new List<PhaseApproval>();
        [DefaultValue(false)]
        public bool IsVisibleOnHome { get; set; } = false;
        public string Phase1_Status { get; set; } = "On Progress";
        public string Phase2_Status { get; set; } = "On Progress";
        public string Phase3_Status { get; set; } = "On Progress";
        public bool IsPhase1ReleasedToAll { get; set; } = false;
        public bool IsPhase2ReleasedToAll { get; set; } = false;
        public bool IsPhase3ReleasedToAll { get; set; } = false;
        public int CreatedByUserId { get; set; }
        public string? MassPro_Status { get; set; }
        public string? EOL_Status { get; set; }
        public string? Remarks { get; set; }
        public string OverallStatus { get; set; } = "On Progress";
        public DateTime? Phase1_SignOffDate { get; set; }
        public DateTime? Phase2_SignOffDate { get; set; }
        public DateTime? Phase3_SignOffDate { get; set; }
    }
    public class Customer
    {
        [Key]
        public int CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
    }
    public class Department
    {
        [Key]
        public int DepartmentId { get; set; }
        public string DepartmentName { get; set; } = string.Empty;
    }
}
