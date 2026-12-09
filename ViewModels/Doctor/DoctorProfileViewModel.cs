using System.ComponentModel.DataAnnotations;

namespace ladycare.ViewModels.DoctorPanelPanel
{
    public class DoctorProfileViewModel
    {
        // بيانات يقدر الدكتور يعدلها
        [Required(ErrorMessage = "Full name is required")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Invalid phone number")]
        [Display(Name = "Phone Number")]
        public string? PhoneNumber { get; set; }

        // للعرض فقط (بيتحكم فيها الأدمن)
        public string Email { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public decimal ConsultationFee { get; set; }
        public bool IsApproved { get; set; }
        public bool IsActive { get; set; }
    }
}