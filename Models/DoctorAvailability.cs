
using System;
using System.ComponentModel.DataAnnotations;

namespace ladycare.Models
{
    public class DoctorAvailability
    {
        public int Id { get; set; }

        [Required]
        public int DoctorId { get; set; }

        public Doctor Doctor { get; set; } = null!;

        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Range(5, 240)]
        public int SlotDurationMinutes { get; set; } = 30;

        public TimeSpan? BreakStart { get; set; }

        public TimeSpan? BreakEnd { get; set; }

        public bool IsAvailable { get; set; } = true;
    }
}
