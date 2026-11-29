using System.ComponentModel.DataAnnotations;

namespace ladycare.ViewModels.Admin
{
    public class SpecializationEditViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Specialization Name")]
        public string Name { get; set; } = string.Empty;
    }
}