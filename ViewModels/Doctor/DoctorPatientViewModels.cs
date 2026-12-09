namespace ladycare.ViewModels.DoctorPanel
{
    public class DoctorPatientListItemViewModel
    {
        public string PatientId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }

        public int TotalAppointments { get; set; }
        public DateTime? LastAppointmentDate { get; set; }
    }

    public class DoctorPatientDetailsViewModel
    {
        public string PatientId { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }

        public List<DoctorAppointmentViewModel> Appointments { get; set; } = new();
    }
}