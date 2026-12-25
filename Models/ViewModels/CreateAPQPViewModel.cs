using System.ComponentModel.DataAnnotations;

namespace APQPDashboard.Models.ViewModels
{
    public class CreateAPQPViewModel
    {
        [Required(ErrorMessage = "Customer Name is required.")]
        public string CustomerName { get; set; } = string.Empty;

        [Required(ErrorMessage = "OSIE P/N is required.")]
        public string OSIE_PN { get; set; } = string.Empty;

        [Required(ErrorMessage = "Customer P/N is required.")]
        public string Customer_PN { get; set; } = string.Empty;

        [Required(ErrorMessage = "Description is required.")]
        public string Description { get; set; } = string.Empty;
    }
}
