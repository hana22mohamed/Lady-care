namespace ladycare.ViewModels.Admin
{
    public class AppointmentViewModel
    {
        public int Id { get; set; }
        public string PatientName { get; set; } = "";
        public string PatientEmail { get; set; } = "";
        public string DoctorName { get; set; } = "";
        public string ServiceName { get; set; } = "";
        public DateTime AppointmentDate { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = "";
    }
}