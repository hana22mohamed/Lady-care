namespace ladycare.ViewModels.DoctorPanel
{
    public class DoctorAppointmentViewModel
    {
        public int Id { get; set; }

        public string PatientName { get; set; } = string.Empty;
        public string PatientEmail { get; set; } = string.Empty;
        public string? PatientPhone { get; set; }

        public string ServiceName { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public decimal Price { get; set; }
        public string? Notes { get; set; }
        public string Status { get; set; } = string.Empty;

        // الأزرار اللي تظهر بحسب الحالة
        public bool CanConfirm => Status == "Pending";
        public bool CanReject => Status == "Pending";
        public bool CanComplete => Status == "Confirmed";
    }

    public class DoctorAppointmentsListViewModel
    {
        // today | upcoming | previous | all
        public string Filter { get; set; } = "upcoming";

        public List<DoctorAppointmentViewModel> Appointments { get; set; } = new();
    }
}