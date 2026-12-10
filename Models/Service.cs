
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace ladycare.Models
{
    public class Service
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [Range(0, 100000)]
        public decimal Price { get; set; }

        public string? ImageUrl { get; set; }

        public bool IsActive { get; set; } = true;

        public ICollection<DoctorService> DoctorServices { get; set; }
            = new List<DoctorService>();
    }
}
