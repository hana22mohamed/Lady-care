using ladycare.Data;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AppointmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search, string? status)
        {
            var query = _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.ApplicationUser)
                .Include(a => a.Service)
                .AsQueryable();

            // Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                query = query.Where(a =>
                    a.Patient.FullName.Contains(search) ||
                    a.Patient.Email!.Contains(search) ||
                    a.Doctor.ApplicationUser.FullName.Contains(search) ||
                    a.Service.Name.Contains(search));
            }

            // Filter by status
            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(a => a.Status == status);
            }

            var appointments = await query
                .OrderByDescending(a => a.AppointmentDate)
                .Select(a => new AppointmentViewModel
                {
                    Id = a.Id,
                    PatientName = a.Patient.FullName,
                    PatientEmail = a.Patient.Email ?? "",
                    DoctorName = a.Doctor.ApplicationUser.FullName,
                    ServiceName = a.Service.Name,
                    AppointmentDate = a.AppointmentDate,
                    Notes = a.Notes,
                    Status = a.Status
                })
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Status = status;

            return View(
                "~/Areas/Admin/Views/Appointments/Index.cshtml",
                appointments);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var appointment = await _context.Appointments
                .Where(a => a.Id == id)
                .Select(a => new AppointmentViewModel
                {
                    Id = a.Id,
                    PatientName = a.Patient.FullName,
                    PatientEmail = a.Patient.Email ?? "",
                    DoctorName = a.Doctor.ApplicationUser.FullName,
                    ServiceName = a.Service.Name,
                    AppointmentDate = a.AppointmentDate,
                    Notes = a.Notes,
                    Status = a.Status
                })
                .FirstOrDefaultAsync();

            if (appointment == null)
            {
                return NotFound();
            }

            return View(
                "~/Areas/Admin/Views/Appointments/Details.cshtml",
                appointment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            var allowedStatuses = new[]
            {
                "Pending",
                "Confirmed",
                "Completed",
                "Cancelled"
            };

            if (!allowedStatuses.Contains(status))
            {
                return BadRequest();
            }

            var appointment = await _context.Appointments.FindAsync(id);

            if (appointment == null)
            {
                return NotFound();
            }

            appointment.Status = status;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}