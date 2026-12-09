namespace ladycare.ViewModels.DoctorPanelPanel
{
    public class DoctorDashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;
        public string Specialization { get; set; } = string.Empty;
        public decimal ConsultationFee { get; set; }

        // لسه مفيش Appointment model، فالأرقام دي placeholders
        public int UpcomingAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public int TodayAppointments { get; set; }
    }
}