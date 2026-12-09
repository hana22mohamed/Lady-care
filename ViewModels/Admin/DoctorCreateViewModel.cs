
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ladycare.ViewModels.Admin
{
    public class DoctorCreateViewModel
    {
        [Required]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [MinLength(6)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Specialization")]
        public int SpecializationId { get; set; }

        [Range(0, 100000)]
        [Display(Name = "Consultation Fee")]
        public decimal ConsultationFee { get; set; }

        [Display(Name = "Doctor's Photo")]
        public IFormFile? ProfilePhoto { get; set; }
    }
}
