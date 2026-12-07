
using ladycare.Data;
using ladycare.Models;
using ladycare.ViewModels.Patient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Areas.Patient.Controllers
{
    [Area("Patient")]
    [Authorize(Roles = "Patient")]
    public class DashboardController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDbContext _context;

        public DashboardController(
            UserManager<ApplicationUser> userManager,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Get the currently logged-in patient
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return RedirectToAction(
                    "Index", "Home", new { area = "" });
            }

            // Retrieve only this patient's appointments
            var appointments = await _context.Appointments
                .Where(a => a.PatientId == user.Id)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.ApplicationUser)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.Specialization)
                .Include(a => a.Service)
                .OrderBy(a => a.AppointmentDate < DateTime.Now)
                .ThenBy(a => a.AppointmentDate)
                .ToListAsync();

            // Get distinct doctors from non-cancelled appointments
            var bookedDoctorIds = appointments
                .Where(a =>
                    a.Status != AppointmentStatus.Cancelled &&
                    a.Status != AppointmentStatus.Rejected)
                .Select(a => a.DoctorId)
                .Distinct()
                .ToList();

            // Retrieve only doctors booked by this patient
            var doctors = await _context.Doctors
                .Where(d =>
                    bookedDoctorIds.Contains(d.Id) &&
                    d.IsApproved &&
                    d.IsActive)
                .Include(d => d.ApplicationUser)
                .Include(d => d.Specialization)
                .ToListAsync();

            // Retrieve active services offered by those doctors
            var services = await _context.DoctorServices
                .Where(ds =>
                    bookedDoctorIds.Contains(ds.DoctorId) &&
                    ds.IsActive &&
                    ds.Service.IsActive)
                .Select(ds => ds.Service)
                .Distinct()
                .ToListAsync();

            var model = new PatientDashboardViewModel
            {
                FullName = user.FullName ?? string.Empty,
                Appointments = appointments,
                Doctors = doctors,
                Services = services
            };

            return View(model);
        }
    }
}
