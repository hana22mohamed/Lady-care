
using System;
using System.ComponentModel.DataAnnotations;

namespace ladycare.Models
{
    public class Appointment
    {
        public int Id { get; set; }

        [Required]
        public string PatientId { get; set; } = string.Empty;

        public ApplicationUser Patient { get; set; } = null!;

        [Required]
        public int DoctorId { get; set; }

        public Doctor Doctor { get; set; } = null!;

        [Required]
        public int ServiceId { get; set; }

        public Service Service { get; set; } = null!;

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Range(0, 100000)]
        public decimal Price { get; set; }

        [StringLength(500)]
        public string? Notes { get; set; }

        [Required]
        [StringLength(30)]
        public string Status { get; set; } = "Pending";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
