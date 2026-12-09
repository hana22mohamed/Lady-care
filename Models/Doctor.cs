
using System.ComponentModel.DataAnnotations;

namespace ladycare.Models
{
    public class Doctor
    {
        public int Id { get; set; }

        [Required]
        public string ApplicationUserId { get; set; } = string.Empty;

        public ApplicationUser ApplicationUser { get; set; } = null!;

        public int SpecializationId { get; set; }

        public Specialization Specialization { get; set; } = null!;

        [Range(0, 100000)]
        public decimal ConsultationFee { get; set; }

        public bool IsApproved { get; set; } = false;

        public bool IsActive { get; set; } = true;

        public string? ImageUrl { get; set; }

        public ICollection<DoctorService> DoctorServices { get; set; }
            = new List<DoctorService>();
    }
}
