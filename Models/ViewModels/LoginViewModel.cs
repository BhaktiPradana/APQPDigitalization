using System.ComponentModel.DataAnnotations;

namespace APQPDashboard.Models.ViewModels
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Badge Number wajib diisi.")]
        public string BadgeNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password wajib diisi.")]
        public string Password { get; set; } = string.Empty;
    }
}
