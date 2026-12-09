using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ladycare.ViewModels.Patient
{
    public class AppointmentBookingViewModel
    {
        [Required]
        public int DoctorId { get; set; }

        [Required]
        public int ServiceId { get; set; }

        [Required]
        [DataType(DataType.DateTime)]
        public DateTime AppointmentDate { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public List<SelectListItem> Services { get; set; }
            = new List<SelectListItem>();
    }
}