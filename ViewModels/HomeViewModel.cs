using ladycare.Models;

namespace ladycare.ViewModels
{
    public class HomeViewModel
    {
        public IEnumerable<ladycare.Models.Doctor> Doctors { get; set; }
            = new List<ladycare.Models.Doctor>();

        public IEnumerable<ladycare.Models.Service> Services { get; set; }
            = new List<ladycare.Models.Service>();
    }
}