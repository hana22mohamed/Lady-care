
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ladycare.ViewModels.Admin
{
    public class DoctorEditViewModel
    {
        public int Id { get; set; }

        [Required]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Specialization")]
        public int SpecializationId { get; set; }

        [Range(0, 100000)]
        [Display(Name = "Consultation Fee")]
        public decimal ConsultationFee { get; set; }

        [Display(Name = "Approved")]
        public bool IsApproved { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; }

        [Display(Name = "Doctor's Photo")]
        public IFormFile? ProfilePhoto { get; set; }

        public string? ImageUrl { get; set; }
    }
}
