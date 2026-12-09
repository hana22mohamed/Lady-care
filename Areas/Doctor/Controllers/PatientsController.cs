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
    public class PatientsController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public PatientsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctorId = await GetCurrentDoctorIdAsync();

            if (doctorId == null)
                return Forbid();

            var appointments = await _unitOfWork.Appointments
                .GetByDoctorAsync(doctorId.Value);

            var patients = appointments
                .GroupBy(a => a.PatientId)
                .Select(g =>
                {
                    var first = g.First();

                    return new DoctorPatientListItemViewModel
                    {
                        PatientId = g.Key,
                        FullName = first.Patient?.FullName ?? string.Empty,
                        Email = first.Patient?.Email ?? string.Empty,
                        Phone = first.Patient?.PhoneNumber,
                        TotalAppointments = g.Count(),
                        LastAppointmentDate = g.Max(a => a.AppointmentDate)
                    };
                })
                .OrderBy(p => p.FullName)
                .ToList();

            return View(patients);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var doctorId = await GetCurrentDoctorIdAsync();

            if (doctorId == null)
                return Forbid();

            var appointments = (await _unitOfWork.Appointments
                .GetByDoctorAndPatientAsync(doctorId.Value, id)).ToList();

            // لو مفيش مواعيد بين الدكتور ده والمريض ده، يبقى مالوش حق يشوفه
            if (!appointments.Any())
                return NotFound();

            var patient = appointments.First().Patient;

            var model = new DoctorPatientDetailsViewModel
            {
                PatientId = id,
                FullName = patient?.FullName ?? string.Empty,
                Email = patient?.Email ?? string.Empty,
                Phone = patient?.PhoneNumber,
                Appointments = appointments.Select(a => new DoctorAppointmentViewModel
                {
                    Id = a.Id,
                    PatientName = patient?.FullName ?? string.Empty,
                    ServiceName = a.Service?.Name ?? string.Empty,
                    AppointmentDate = a.AppointmentDate,
                    Price = a.Price,
                    Notes = a.Notes,
                    Status = a.Status
                }).ToList()
            };

            return View(model);
        }

        private async Task<int?> GetCurrentDoctorIdAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return null;

            var doctor = await _unitOfWork.Doctors.GetByUserIdAsync(userId);
            return doctor?.Id;
        }
    }
}