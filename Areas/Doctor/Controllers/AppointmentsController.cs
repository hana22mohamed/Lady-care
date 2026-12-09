using System.Security.Claims;
using ladycare.Models;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.DoctorPanel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.DoctorArea.Controllers
{
    [Area("Doctor")]
    [Authorize(Roles = "Doctor")]
    public class AppointmentsController : Controller
    {
        private static readonly string Pending = AppointmentStatus.Pending.ToString();
        private static readonly string Confirmed = AppointmentStatus.Confirmed.ToString();
        private static readonly string Rejected = AppointmentStatus.Rejected.ToString();
        private static readonly string Cancelled = AppointmentStatus.Cancelled.ToString();
        private static readonly string Completed = AppointmentStatus.Completed.ToString();

        private readonly IUnitOfWork _unitOfWork;

        public AppointmentsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string filter = "upcoming")
        {
            var doctorId = await GetCurrentDoctorIdAsync();

            if (doctorId == null)
                return Forbid();

            var all = await _unitOfWork.Appointments.GetByDoctorAsync(doctorId.Value);

            var now = DateTime.Now;
            var today = now.Date;

            if (filter != "today" && filter != "previous" && filter != "all")
                filter = "upcoming";

            IEnumerable<Appointment> filtered;

            if (filter == "today")
            {
                filtered = all.Where(a => a.AppointmentDate.Date == today);
            }
            else if (filter == "previous")
            {
                filtered = all
                    .Where(a => a.AppointmentDate < now
                             || a.Status == Completed
                             || a.Status == Cancelled
                             || a.Status == Rejected)
                    .OrderByDescending(a => a.AppointmentDate);
            }
            else if (filter == "all")
            {
                filtered = all;
            }
            else
            {
                filtered = all.Where(a => a.AppointmentDate >= now
                                       && (a.Status == Pending || a.Status == Confirmed));
            }

            var model = new DoctorAppointmentsListViewModel
            {
                Filter = filter,
                Appointments = filtered.Select(ToViewModel).ToList()
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var doctorId = await GetCurrentDoctorIdAsync();

            if (doctorId == null)
                return Forbid();

            var appointment = await _unitOfWork.Appointments
                .GetByIdForDoctorAsync(id, doctorId.Value);

            if (appointment == null)
                return NotFound();

            return View(ToViewModel(appointment));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Confirm(int id)
        {
            return ChangeStatusAsync(id, Pending, Confirmed,
                "Appointment confirmed.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Reject(int id)
        {
            return ChangeStatusAsync(id, Pending, Rejected,
                "Appointment rejected.");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Complete(int id)
        {
            return ChangeStatusAsync(id, Confirmed, Completed,
                "Appointment marked as completed.");
        }

        private async Task<IActionResult> ChangeStatusAsync(
            int id, string requiredCurrentStatus, string newStatus, string successMessage)
        {
            var doctorId = await GetCurrentDoctorIdAsync();

            if (doctorId == null)
                return Forbid();

            var appointment = await _unitOfWork.Appointments
                .GetByIdForDoctorAsync(id, doctorId.Value);

            if (appointment == null)
                return NotFound();

            // منع تغيير الحالة بشكل غير منطقي
            if (appointment.Status != requiredCurrentStatus)
            {
                TempData["Error"] =
                    $"This action is not allowed for a {appointment.Status} appointment.";

                return RedirectToAction(nameof(Details), new { id });
            }

            appointment.Status = newStatus;
            _unitOfWork.Appointments.Update(appointment);
            await _unitOfWork.SaveAsync();

            TempData["Success"] = successMessage;
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task<int?> GetCurrentDoctorIdAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return null;

            var doctor = await _unitOfWork.Doctors.GetByUserIdAsync(userId);
            return doctor?.Id;
        }

        private static DoctorAppointmentViewModel ToViewModel(Appointment a)
        {
            return new DoctorAppointmentViewModel
            {
                Id = a.Id,
                PatientName = a.Patient?.FullName ?? string.Empty,
                PatientEmail = a.Patient?.Email ?? string.Empty,
                PatientPhone = a.Patient?.PhoneNumber,
                ServiceName = a.Service?.Name ?? string.Empty,
                AppointmentDate = a.AppointmentDate,
                Price = a.Price,
                Notes = a.Notes,
                Status = a.Status
            };
        }
    }
}