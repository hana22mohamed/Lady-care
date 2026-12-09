
using ladycare.Data;
using ladycare.Models;
using ladycare.ViewModels.Patient;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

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

        [HttpGet]
        public async Task<IActionResult> Book(int doctorId)
        {
            var model = new AppointmentBookingViewModel
            {
                DoctorId = doctorId,
                AppointmentDate = DateTime.Today.AddDays(1)
            };

            if (!await PopulateBookingData(model))
                return NotFound();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Book(
            AppointmentBookingViewModel model)
        {
            if (!await PopulateBookingData(model))
                return NotFound();

            if (model.AppointmentDate.Date < DateTime.Today)
            {
                ModelState.AddModelError(
                    nameof(model.AppointmentDate),
                    "Please select today or a future date.");
            }

            bool validTimeFormat = TimeSpan.TryParseExact(
                model.SelectedTime,
                @"hh\:mm",
                CultureInfo.InvariantCulture,
                out TimeSpan selectedTime);

            DateTime requestedDate = model.AppointmentDate.Date;

            if (!validTimeFormat)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedTime),
                    "Please select a valid appointment time.");
            }
            else
            {
                requestedDate = requestedDate.Add(selectedTime);

                if (requestedDate <= DateTime.Now)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedTime),
                        "Please select a future appointment time.");
                }

                var availableSlots = await GetAvailableSlotsAsync(
                    model.DoctorId,
                    model.AppointmentDate.Date);

                if (!availableSlots.Contains(selectedTime))
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedTime),
                        "This time slot is no longer available. Please select another time.");
                }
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
                    nameof(model.ServiceId),
                    "This service is not available for the selected doctor.");
            }

            if (!ModelState.IsValid)
                return View(model);

            var patientId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(patientId))
                return Challenge();

            // Final collision check before saving.
            bool isDoctorBusy = await _context.Appointments
                .AnyAsync(a =>
                    a.DoctorId == model.DoctorId &&
                    a.AppointmentDate == requestedDate &&
                    (a.Status == "Pending" ||
                     a.Status == "Confirmed"));

            if (isDoctorBusy)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedTime),
                    "This appointment time has just been booked. Please select another time.");

                await PopulateBookingData(model);
                return View(model);
            }

            var appointment = new Appointment
            {
                PatientId = patientId,
                DoctorId = model.DoctorId,
                ServiceId = model.ServiceId,
                AppointmentDate = requestedDate,
                Price = doctorService!.Price,
                Notes = model.Notes,
                Status = "Pending",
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

        // =========================================
        // AVAILABLE SLOTS AJAX ENDPOINT
        // =========================================

        [HttpGet]
        public async Task<IActionResult> AvailableSlots(
            int doctorId,
            DateTime date)
        {
            bool doctorExists = await _context.Doctors
                .AnyAsync(d =>
                    d.Id == doctorId &&
                    d.IsActive &&
                    d.IsApproved);

            if (!doctorExists)
                return NotFound();

            var slots = await GetAvailableSlotsAsync(
                doctorId,
                date.Date);

            return Json(slots
                .Select(s => s.ToString(@"hh\:mm"))
                .ToList());
        }

        // =========================================
        // GENERATE AVAILABLE SLOTS
        // =========================================

        private async Task<List<TimeSpan>> GetAvailableSlotsAsync(
            int doctorId,
            DateTime date)
        {
            var slots = new List<TimeSpan>();

            if (date.Date < DateTime.Today)
                return slots;

            bool isUnavailable =
                await _context.DoctorUnavailableDates.AnyAsync(d =>
                    d.DoctorId == doctorId &&
                    d.Date == date.Date);

            if (isUnavailable)
                return slots;

            var schedule = await _context.DoctorAvailabilities
                .FirstOrDefaultAsync(a =>
                    a.DoctorId == doctorId &&
                    a.DayOfWeek == date.DayOfWeek &&
                    a.IsAvailable);

            if (schedule == null ||
                schedule.StartTime >= schedule.EndTime ||
                schedule.SlotDurationMinutes <= 0)
            {
                return slots;
            }

            var dayStart = date.Date;
            var dayEnd = dayStart.AddDays(1);

            var bookedAppointments = await _context.Appointments
                .Where(a =>
                    a.DoctorId == doctorId &&
                    a.AppointmentDate >= dayStart &&
                    a.AppointmentDate < dayEnd &&
                    (a.Status == "Pending" ||
                     a.Status == "Confirmed"))
                .Select(a => a.AppointmentDate)
                .ToListAsync();

            int duration = schedule.SlotDurationMinutes;

            for (
                TimeSpan slotStart = schedule.StartTime;
                slotStart.Add(TimeSpan.FromMinutes(duration))
                    <= schedule.EndTime;
                slotStart = slotStart.Add(
                    TimeSpan.FromMinutes(duration)))
            {
                TimeSpan slotEnd = slotStart.Add(
                    TimeSpan.FromMinutes(duration));

                // Exclude break overlap.
                if (schedule.BreakStart.HasValue &&
                    schedule.BreakEnd.HasValue)
                {
                    bool overlapsBreak =
                        slotStart < schedule.BreakEnd.Value &&
                        slotEnd > schedule.BreakStart.Value;

                    if (overlapsBreak)
                        continue;
                }

                DateTime slotDateTime = date.Date.Add(slotStart);
                DateTime slotEndDateTime = date.Date.Add(slotEnd);

                if (slotDateTime <= DateTime.Now)
                    continue;

                // Exclude occupied time intervals.
                bool isBooked = bookedAppointments.Any(booked =>
                    booked < slotEndDateTime &&
                    booked.AddMinutes(duration) > slotDateTime);

                if (isBooked)
                    continue;

                slots.Add(slotStart);
            }

            return slots;
        }

        // =========================================
        // MY APPOINTMENTS
        // =========================================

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

        // =========================================
        // APPOINTMENT DETAILS
        // =========================================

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
                return NotFound();

            return View(appointment);
        }

        // =========================================
        // CANCEL APPOINTMENT
        // =========================================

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
                return NotFound();

            if (appointment.AppointmentDate <= DateTime.Now ||
                (appointment.Status != "Pending" &&
                 appointment.Status != "Confirmed"))
            {
                TempData["ErrorMessage"] =
                    "This appointment cannot be cancelled.";

                return RedirectToAction(nameof(MyAppointments));
            }

            appointment.Status = "Cancelled";

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your appointment has been cancelled successfully.";

            return RedirectToAction(nameof(MyAppointments));
        }

        // =========================================
        // POPULATE BOOKING DATA
        // =========================================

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
                return false;

            model.DoctorName = doctor.ApplicationUser.FullName;

            model.Services = await _context.DoctorServices
                .Where(ds =>
                    ds.DoctorId == model.DoctorId &&
                    ds.IsActive &&
                    ds.Doctor.IsActive &&
                    ds.Doctor.IsApproved &&
                    ds.Service.IsActive)
                .Select(ds => new SelectListItem
                {
                    Value = ds.ServiceId.ToString(),
                    Text = ds.Service.Name + " - " +
                           ds.Price.ToString("0.00") + " EGP",
                    Selected = ds.ServiceId == model.ServiceId
                })
                .ToListAsync();

            model.AvailableSlots = new List<SelectListItem>();

            if (model.AppointmentDate != default)
            {
                var slots = await GetAvailableSlotsAsync(
                    model.DoctorId,
                    model.AppointmentDate.Date);

                model.AvailableSlots = slots
                    .Select(s => new SelectListItem
                    {
                        Value = s.ToString(@"hh\:mm"),
                        Text = DateTime.Today.Add(s).ToString("hh:mm tt"),
                        Selected =
                            s.ToString(@"hh\:mm") == model.SelectedTime
                    })
                    .ToList();
            }

            return true;
        }
    }
}
