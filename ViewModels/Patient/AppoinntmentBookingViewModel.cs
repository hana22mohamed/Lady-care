
using System;
using System.Collections.Generic;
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
        [DataType(DataType.Date)]
        public DateTime AppointmentDate { get; set; }

        [Required(ErrorMessage = "Please select an available time.")]
        public string SelectedTime { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Notes { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public List<SelectListItem> Services { get; set; }
            = new List<SelectListItem>();

        public List<SelectListItem> AvailableSlots { get; set; }
            = new List<SelectListItem>();
    }
}
