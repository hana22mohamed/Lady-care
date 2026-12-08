namespace ladycare.ViewModels.Admin
{
    public class ReportViewModel
    {
        public int TotalPatients { get; set; }

        public int TotalDoctors { get; set; }
        public int ApprovedDoctors { get; set; }

        public int TotalServices { get; set; }
        public int ActiveServices { get; set; }

        public int TotalAppointments { get; set; }
        public int PendingAppointments { get; set; }
        public int ConfirmedAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
    }
}