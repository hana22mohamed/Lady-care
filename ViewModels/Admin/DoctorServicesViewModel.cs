
using System.ComponentModel.DataAnnotations;

namespace ladycare.ViewModels.Admin
{
    public class DoctorServicesViewModel
    {
        public int DoctorId { get; set; }

        public string DoctorName { get; set; } = string.Empty;

        public List<DoctorServiceItemViewModel> Services { get; set; }
            = new List<DoctorServiceItemViewModel>();
    }

    public class DoctorServiceItemViewModel
    {
        public int ServiceId { get; set; }

        public string ServiceName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public bool IsClinicServiceActive { get; set; }

        public bool IsAssigned { get; set; }

        [Range(0, 100000,
            ErrorMessage = "Price must be between 0 and 100000.")]
        public decimal Price { get; set; }
    }
}
