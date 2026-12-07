using ladycare.Data;
using ladycare.ViewModels.Patient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Areas.Patient.Controllers
{
    [Area("Patient")]
    [Authorize(Roles = "Patient")]
    public class DoctorsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DoctorsController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var doctors = await _context.Doctors
                .AsNoTracking()
                .Include(d => d.ApplicationUser)
                .Include(d => d.Specialization)
                .Where(d => d.IsApproved && d.IsActive)
                .OrderBy(d => d.ApplicationUser.FullName)
                .Select(d => new DoctorListViewModel
                {
                    Id = d.Id,
                    FullName = d.ApplicationUser.FullName,
                    Specialization = d.Specialization.Name,
                    ConsultationFee = d.ConsultationFee
                })
                .ToListAsync();

            return View(doctors);
        }
    }
}