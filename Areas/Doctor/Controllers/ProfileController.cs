using System.Security.Claims;
using ladycare.Models;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.DoctorPanelPanel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.DoctorArea.Controllers
{
    [Area("Doctor")]
    [Authorize(Roles = "Doctor")]
    public class ProfileController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfileController(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _unitOfWork.Doctors.GetByUserIdAsync(userId!);

            if (doctor == null)
                return Forbid();

            return View(BuildModel(doctor));
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _unitOfWork.Doctors.GetByUserIdAsync(userId!);

            if (doctor == null)
                return Forbid();

            return View(BuildModel(doctor));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DoctorProfileViewModel model)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var doctor = await _unitOfWork.Doctors.GetByUserIdAsync(userId!);

            if (doctor == null)
                return Forbid();

            // الحقول اللي للعرض فقط بنجيبها من الـ DB، مش من الفورم
            model.Email = doctor.ApplicationUser.Email ?? string.Empty;
            model.Specialization = doctor.Specialization.Name;
            model.ConsultationFee = doctor.ConsultationFee;
            model.IsApproved = doctor.IsApproved;
            model.IsActive = doctor.IsActive;

            if (!ModelState.IsValid)
                return View(model);

            // بنعدل الاسم والتليفون بس
            doctor.ApplicationUser.FullName = model.FullName;
            doctor.ApplicationUser.PhoneNumber = model.PhoneNumber;

            var result = await _userManager.UpdateAsync(doctor.ApplicationUser);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                return View(model);
            }

            TempData["Success"] = "Profile updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        private static DoctorProfileViewModel BuildModel(ladycare.Models.Doctor doctor)
        {
            return new DoctorProfileViewModel
            {
                FullName = doctor.ApplicationUser.FullName,
                PhoneNumber = doctor.ApplicationUser.PhoneNumber,
                Email = doctor.ApplicationUser.Email ?? string.Empty,
                Specialization = doctor.Specialization.Name,
                ConsultationFee = doctor.ConsultationFee,
                IsApproved = doctor.IsApproved,
                IsActive = doctor.IsActive
            };
        }
    }
}