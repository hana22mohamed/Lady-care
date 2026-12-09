
using System;
using System.ComponentModel.DataAnnotations;

namespace ladycare.Models
{
    public class DoctorUnavailableDate
    {
        public int Id { get; set; }

        [Required]
        public int DoctorId { get; set; }

        public Doctor Doctor { get; set; } = null!;

        [Required]
        public DateTime Date { get; set; }

        [StringLength(250)]
        public string? Reason { get; set; }
    }
}
