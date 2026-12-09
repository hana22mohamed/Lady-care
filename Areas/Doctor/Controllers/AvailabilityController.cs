
using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using ladycare.Data;
using ladycare.Models;
using ladycare.ViewModels.DoctorPanelPanel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Areas.DoctorArea.Controllers
{
    [Area("Doctor")]
    [Authorize(Roles = "Doctor")]
    public class AvailabilityController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AvailabilityController(ApplicationDbContext context)
        {
            _context = context;
        }

        // =========================================
        // VIEW WEEKLY SCHEDULE
        // =========================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctor = await GetCurrentDoctorAsync();

            if (doctor == null)
                return Forbid();

            var model = await BuildViewModelAsync(doctor.Id);

            return View(model);
        }

        // =========================================
        // SAVE WEEKLY SCHEDULE
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSchedule(
            DoctorAvailabilityViewModel model)
        {
            var doctor = await GetCurrentDoctorAsync();

            if (doctor == null)
                return Forbid();

            if (model.Days == null ||
                model.Days.Count != 7 ||
                model.Days.Select(d => d.DayOfWeek).Distinct().Count() != 7)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Please submit exactly one schedule for each day of the week.");
            }
            else
            {
                foreach (var day in model.Days)
                {
                    if (!day.IsAvailable)
                        continue;

                    if (day.StartTime >= day.EndTime)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"{day.DayOfWeek}: End time must be later than start time.");
                    }

                    if (day.SlotDurationMinutes < 5 ||
                        day.SlotDurationMinutes > 240)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"{day.DayOfWeek}: Appointment duration must be between 5 and 240 minutes.");
                    }

                    bool hasBreakStart = day.BreakStart.HasValue;
                    bool hasBreakEnd = day.BreakEnd.HasValue;

                    if (hasBreakStart != hasBreakEnd)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            $"{day.DayOfWeek}: Enter both break start and break end times.");
                    }
                    else if (hasBreakStart && hasBreakEnd)
                    {
                        if (day.BreakStart >= day.BreakEnd ||
                            day.BreakStart < day.StartTime ||
                            day.BreakEnd > day.EndTime)
                        {
                            ModelState.AddModelError(
                                string.Empty,
                                $"{day.DayOfWeek}: Break must be inside working hours and have a valid time range.");
                        }
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateUnavailableDatesAsync(model, doctor.Id);
                return View("Index", model);
            }

            var existingSchedules = await _context.DoctorAvailabilities
                .Where(a => a.DoctorId == doctor.Id)
                .ToListAsync();

            _context.DoctorAvailabilities.RemoveRange(existingSchedules);

            foreach (var day in model.Days)
            {
                var availability = new DoctorAvailability
                {
                    DoctorId = doctor.Id,
                    DayOfWeek = day.DayOfWeek,
                    IsAvailable = day.IsAvailable,
                    StartTime = day.StartTime,
                    EndTime = day.EndTime,
                    SlotDurationMinutes = day.SlotDurationMinutes,
                    BreakStart = day.BreakStart,
                    BreakEnd = day.BreakEnd
                };

                _context.DoctorAvailabilities.Add(availability);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Your weekly availability has been saved successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================
        // ADD UNAVAILABLE DATE
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddUnavailableDate(
            DateTime date,
            string? reason)
        {
            var doctor = await GetCurrentDoctorAsync();

            if (doctor == null)
                return Forbid();

            date = date.Date;

            if (date < DateTime.Today)
            {
                TempData["ErrorMessage"] =
                    "You cannot add an unavailable date in the past.";

                return RedirectToAction(nameof(Index));
            }

            bool alreadyExists = await _context.DoctorUnavailableDates
                .AnyAsync(d =>
                    d.DoctorId == doctor.Id &&
                    d.Date == date);

            if (alreadyExists)
            {
                TempData["ErrorMessage"] =
                    "This unavailable date already exists.";

                return RedirectToAction(nameof(Index));
            }

            var unavailableDate = new DoctorUnavailableDate
            {
                DoctorId = doctor.Id,
                Date = date,
                Reason = string.IsNullOrWhiteSpace(reason)
                    ? null
                    : reason.Trim()
            };

            _context.DoctorUnavailableDates.Add(unavailableDate);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Unavailable date added successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================
        // DELETE UNAVAILABLE DATE
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUnavailableDate(int id)
        {
            var doctor = await GetCurrentDoctorAsync();

            if (doctor == null)
                return Forbid();

            var unavailableDate = await _context.DoctorUnavailableDates
                .FirstOrDefaultAsync(d =>
                    d.Id == id &&
                    d.DoctorId == doctor.Id);

            if (unavailableDate == null)
                return NotFound();

            _context.DoctorUnavailableDates.Remove(unavailableDate);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Unavailable date removed successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================
        // HELPER METHODS
        // =========================================

        private async Task<Doctor?> GetCurrentDoctorAsync()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return null;

            return await _context.Doctors
                .FirstOrDefaultAsync(d =>
                    d.ApplicationUserId == userId);
        }

        private async Task<DoctorAvailabilityViewModel>
            BuildViewModelAsync(int doctorId)
        {
            var model = new DoctorAvailabilityViewModel();

            var savedSchedules = await _context.DoctorAvailabilities
                .Where(a => a.DoctorId == doctorId)
                .ToListAsync();

            foreach (DayOfWeek day in Enum.GetValues(typeof(DayOfWeek)))
            {
                var saved = savedSchedules
                    .FirstOrDefault(a => a.DayOfWeek == day);

                model.Days.Add(new DoctorAvailabilityDayViewModel
                {
                    DayOfWeek = day,
                    IsAvailable = saved?.IsAvailable ?? false,
                    StartTime = saved?.StartTime ?? new TimeSpan(9, 0, 0),
                    EndTime = saved?.EndTime ?? new TimeSpan(17, 0, 0),
                    SlotDurationMinutes =
                        saved?.SlotDurationMinutes ?? 30,
                    BreakStart = saved?.BreakStart,
                    BreakEnd = saved?.BreakEnd
                });
            }

            await PopulateUnavailableDatesAsync(model, doctorId);

            return model;
        }

        private async Task PopulateUnavailableDatesAsync(
            DoctorAvailabilityViewModel model,
            int doctorId)
        {
            model.UnavailableDates = await _context.DoctorUnavailableDates
                .Where(d => d.DoctorId == doctorId)
                .OrderBy(d => d.Date)
                .Select(d => new UnavailableDateItemViewModel
                {
                    Id = d.Id,
                    Date = d.Date,
                    Reason = d.Reason
                })
                .ToListAsync();
        }
    }
}
