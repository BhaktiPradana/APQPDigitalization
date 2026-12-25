using System.ComponentModel.DataAnnotations;

namespace APQPDashboard.Models.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Full Name wajib diisi.")]
        public string Fullname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Badge Number wajib diisi.")]
        public string BadgeNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password wajib diisi.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email wajib diisi.")]
        [EmailAddress(ErrorMessage = "Format email tidak valid.")]
        public string Email { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Role wajib dipilih.")]
        public int RoleId { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Department wajib dipilih.")]
        public int DepartmentId { get; set; }

        [Display(Name = "Signature File (Wajib .png)")]
        public IFormFile? SignatureFile { get; set; }
    }
}
