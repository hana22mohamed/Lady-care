using System.Security.Claims;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.DoctorPanel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.DoctorArea.Controllers
{
    [Area("Doctor")]
    [Authorize(Roles = "Doctor")]
    public class ServicesController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public ServicesController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
                return Forbid();

            var doctor = await _unitOfWork.Doctors.GetByUserIdAsync(userId);

            if (doctor == null)
                return Forbid();

            var doctorServices = await _unitOfWork.Doctors
                .GetDoctorServicesAsync(doctor.Id);

            var model = doctorServices
                .Select(ds => new DoctorServiceItemViewModel
                {
                    ServiceId = ds.ServiceId,
                    Name = ds.Service.Name,
                    Description = ds.Service.Description,
                    DoctorPrice = ds.Price,
                    ClinicPrice = ds.Service.Price,
                    IsActiveForDoctor = ds.IsActive,
                    IsActiveInClinic = ds.Service.IsActive
                })
                .ToList();

            return View(model);
        }
    }
}