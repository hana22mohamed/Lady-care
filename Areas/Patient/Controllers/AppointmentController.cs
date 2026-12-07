using ladycare.Data;
using ladycare.Models;
using ladycare.ViewModels.Patient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace ladycare.Areas.Patient.Controllers
{
    [Area("Patient")]
    [Authorize(Roles = "Patient")]
    public class AppointmentsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AppointmentsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Booking - GET
        [HttpGet]
        public async Task<IActionResult> Book(int doctorId)
        {
            var model = new AppointmentBookingViewModel
            {
                DoctorId = doctorId,
                AppointmentDate = DateTime.Now.AddDays(1)
            };

            var doctorExists = await PopulateBookingData(model);

            if (!doctorExists)
            {
                return NotFound();
            }

            return View(model);
        }

        // Booking - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(
            AppointmentBookingViewModel model)
        {
            var doctorExists = await PopulateBookingData(model);

            if (!doctorExists)
            {
                return NotFound();
            }

            if (model.AppointmentDate <= DateTime.Now)
            {
                ModelState.AddModelError(
                    "AppointmentDate",
                    "Please select a future appointment date.");
            }

            var doctorService = await _context.DoctorServices
                .Include(ds => ds.Doctor)
                .Include(ds => ds.Service)
                .FirstOrDefaultAsync(ds =>
                    ds.DoctorId == model.DoctorId &&
                    ds.ServiceId == model.ServiceId &&
                    ds.IsActive &&
                    ds.Doctor.IsActive &&
                    ds.Doctor.IsApproved &&
                    ds.Service.IsActive);

            if (doctorService == null)
            {
                ModelState.AddModelError(
                    "ServiceId",
                    "This service is not available for the selected doctor.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var patientId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(patientId))
            {
                return Challenge();
            }

            var requestedDate = model.AppointmentDate;

            var isDoctorBusy = await _context.Appointments
                .AnyAsync(a =>
                    a.DoctorId == model.DoctorId &&
                    a.AppointmentDate == requestedDate &&
                    (a.Status == AppointmentStatus.Pending ||
                     a.Status == AppointmentStatus.Confirmed));
            if (isDoctorBusy)
            {
                ModelState.AddModelError(
                    "AppointmentDate",
                    "This appointment time is already booked.");

                return View(model);
            }

            var appointment = new Appointment
            {
                PatientId = patientId,
                DoctorId = model.DoctorId,
                ServiceId = model.ServiceId,
                AppointmentDate = model.AppointmentDate,
                Price = doctorService!.Price,
                Notes = model.Notes,
                Status = AppointmentStatus.Pending,
                CreatedAt = DateTime.Now
            };

            _context.Appointments.Add(appointment);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your appointment has been booked successfully.";

            return RedirectToAction(
                nameof(Book),
                new { doctorId = model.DoctorId });
        }
        // My Appointments
        [HttpGet]
        public async Task<IActionResult> MyAppointments()
        {
            var patientId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var appointments = await _context.Appointments
                .Include(a => a.Doctor)
                    .ThenInclude(d => d.ApplicationUser)
                .Include(a => a.Service)
                .Where(a => a.PatientId == patientId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            return View(appointments);
        }

        // Appointment Details
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var patientId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var appointment = await _context.Appointments
                .Include(a => a.Doctor)
                  .ThenInclude(d => d.ApplicationUser)
                .Include(a => a.Doctor)
                  .ThenInclude(d => d.Specialization)
                .Include(a => a.Service)
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.PatientId == patientId);

            if (appointment == null)
            {
                return NotFound();
            }

            return View(appointment);
        }

        // Cancel Appointment
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var patientId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            var appointment = await _context.Appointments
                .FirstOrDefaultAsync(a =>
                    a.Id == id &&
                    a.PatientId == patientId);

            if (appointment == null)
            {
                return NotFound();
            }

            if (appointment.AppointmentDate <= DateTime.Now ||
                (appointment.Status != AppointmentStatus.Pending &&
                 appointment.Status != AppointmentStatus.Confirmed))
            {
                TempData["ErrorMessage"] =
                    "This appointment cannot be cancelled.";

                return RedirectToAction(nameof(MyAppointments));
            }

            appointment.Status = AppointmentStatus.Cancelled;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your appointment has been cancelled successfully.";

            return RedirectToAction(nameof(MyAppointments));
        }
        // Load doctor and available services
        private async Task<bool> PopulateBookingData(
            AppointmentBookingViewModel model)
        {
            var doctor = await _context.Doctors
                .Include(d => d.ApplicationUser)
                .FirstOrDefaultAsync(d =>
                    d.Id == model.DoctorId &&
                    d.IsApproved &&
                    d.IsActive);

            if (doctor == null)
            {
                return false;
            }

            model.DoctorName = doctor.ApplicationUser.FullName;

            model.Services = await _context.DoctorServices
                .Where(ds =>
                    ds.DoctorId == model.DoctorId &&
                    ds.IsActive &&
                    ds.Doctor.IsActive &&
                    ds.Doctor.IsApproved &&
                    ds.Service.IsActive)
                .Select(ds => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
                {
                    Value = ds.ServiceId.ToString(),
                    Text = ds.Service.Name + " - " +
                           ds.Price.ToString("0.00") + " EGP",
                    Selected = ds.ServiceId == model.ServiceId
                })
                .ToListAsync();

            return true;
        }
    }
}
