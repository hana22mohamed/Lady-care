
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ladycare.ViewModels.DoctorPanelPanel
{
    public class DoctorAvailabilityViewModel
    {
        public List<DoctorAvailabilityDayViewModel> Days { get; set; }
            = new List<DoctorAvailabilityDayViewModel>();

        public List<UnavailableDateItemViewModel> UnavailableDates { get; set; }
            = new List<UnavailableDateItemViewModel>();
    }

    public class DoctorAvailabilityDayViewModel
    {
        public DayOfWeek DayOfWeek { get; set; }

        public bool IsAvailable { get; set; }

        public TimeSpan StartTime { get; set; } = new TimeSpan(9, 0, 0);

        public TimeSpan EndTime { get; set; } = new TimeSpan(17, 0, 0);

        [Range(5, 240)]
        public int SlotDurationMinutes { get; set; } = 30;

        public TimeSpan? BreakStart { get; set; }

        public TimeSpan? BreakEnd { get; set; }
    }

    public class UnavailableDateItemViewModel
    {
        public int Id { get; set; }

        public DateTime Date { get; set; }

        public string? Reason { get; set; }
    }
}
