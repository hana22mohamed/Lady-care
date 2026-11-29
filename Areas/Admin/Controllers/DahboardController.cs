using ladycare.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var totalDoctors = await _context.Doctors.CountAsync();

            var activeDoctors = await _context.Doctors
                .CountAsync(d => d.IsActive);

            var pendingDoctors = await _context.Doctors
                .CountAsync(d => !d.IsApproved);

            var totalSpecializations =
                await _context.Specializations.CountAsync();

            ViewBag.TotalDoctors = totalDoctors;
            ViewBag.ActiveDoctors = activeDoctors;
            ViewBag.PendingDoctors = pendingDoctors;
            ViewBag.TotalSpecializations = totalSpecializations;

            return View();
        }
    }
}