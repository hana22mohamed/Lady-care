using System.Security.Claims;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.DoctorPanelPanel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.DoctorArea.Controllers
{
    [Area("Doctor")]
    [Authorize(Roles = "Doctor")]
    public class DashboardController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public DashboardController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _unitOfWork.Doctors.GetByUserIdAsync(userId!);

            if (doctor == null)
                return Forbid();

            var appointments = (await _unitOfWork.Appointments
                .GetByDoctorAsync(doctor.Id)).ToList();

            var now = DateTime.Now;


            var model = new DoctorDashboardViewModel
            {
                FullName = doctor.ApplicationUser.FullName,
                Specialization = doctor.Specialization.Name,
                ConsultationFee = doctor.ConsultationFee,
                TodayAppointments = appointments.Count(a => a.AppointmentDate.Date == now.Date
                                         && (a.Status == "Pending" || a.Status == "Confirmed")),
                PendingAppointments = appointments.Count(a => a.Status == "Pending"),
                UpcomingAppointments = appointments.Count(a => a.AppointmentDate >= now
                                                            && (a.Status == "Pending" || a.Status == "Confirmed"))
            };

            return View(model);
        }
    }
}