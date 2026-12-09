
using ladycare.Models;

namespace ladycare.ViewModels.Patient
{
    public class PatientDashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;

        public List<Appointment> Appointments { get; set; } = new();

        public List<ladycare.Models.Doctor> Doctors { get; set; } = new();

        public List<Service> Services { get; set; } = new();
    }
}
