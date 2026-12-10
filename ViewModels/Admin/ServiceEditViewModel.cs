
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ladycare.ViewModels.Admin
{
    public class ServiceEditViewModel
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

        public IFormFile? ImageFile { get; set; }

        public bool RemoveImage { get; set; }
    }
}
