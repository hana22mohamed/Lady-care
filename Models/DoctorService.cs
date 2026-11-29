using System.ComponentModel.DataAnnotations;

namespace ladycare.Models
{
    public class DoctorService
    {
        public int DoctorId { get; set; }

        public Doctor Doctor { get; set; } = null!;

        public int ServiceId { get; set; }

        public Service Service { get; set; } = null!;

        [Range(0, 100000)]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;
    }
}