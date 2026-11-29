using ladycare.Models;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DoctorsController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly UserManager<ApplicationUser> _userManager;

        public DoctorsController(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
        }

        // =========================
        // Doctors List
        // =========================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctors = await _unitOfWork.Doctors.GetAllAsync();

            return View(doctors);
        }

        // =========================
        // Create Doctor - GET
        // =========================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var specializations =
                await _unitOfWork.Specializations.GetAllAsync();

            ViewBag.Specializations = specializations
                .Where(s => s.IsActive)
                .ToList();

            return View();
        }

        // =========================
        // Create Doctor - POST
        // =========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DoctorCreateViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var specializations =
                    await _unitOfWork.Specializations.GetAllAsync();

                ViewBag.Specializations = specializations
                    .Where(s => s.IsActive)
                    .ToList();

                return View(model);
            }

            var existingUser =
                await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    "Email",
                    "An account with this email already exists.");

                var specializations =
                    await _unitOfWork.Specializations.GetAllAsync();

                ViewBag.Specializations = specializations
                    .Where(s => s.IsActive)
                    .ToList();

                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName
            };

            var userResult = await _userManager.CreateAsync(
                user,
                model.Password);

            if (!userResult.Succeeded)
            {
                foreach (var error in userResult.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                var specializations =
                    await _unitOfWork.Specializations.GetAllAsync();

                ViewBag.Specializations = specializations
                    .Where(s => s.IsActive)
                    .ToList();

                return View(model);
            }

            await _userManager.AddToRoleAsync(user, "Doctor");

            var doctor = new Doctor
            {
                ApplicationUserId = user.Id,
                SpecializationId = model.SpecializationId,
                ConsultationFee = model.ConsultationFee,
                IsApproved = false,
                IsActive = true
            };

            await _unitOfWork.Doctors.AddAsync(doctor);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // Edit Doctor - GET
        // =========================

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var doctor =
                await _unitOfWork.Doctors.GetByIdAsync(id);

            if (doctor == null)
            {
                return NotFound();
            }

            var specializations =
                await _unitOfWork.Specializations.GetAllAsync();

            ViewBag.Specializations = specializations
                .Where(s => s.IsActive)
                .ToList();

            var model = new DoctorEditViewModel
            {
                Id = doctor.Id,
                FullName = doctor.ApplicationUser.FullName,
                Email = doctor.ApplicationUser.Email!,
                SpecializationId = doctor.SpecializationId,
                ConsultationFee = doctor.ConsultationFee,
                IsApproved = doctor.IsApproved,
                IsActive = doctor.IsActive
            };

            return View(model);
        }

        // =========================
        // Edit Doctor - POST
        // =========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            DoctorEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                var specializations =
                    await _unitOfWork.Specializations.GetAllAsync();

                ViewBag.Specializations = specializations
                    .Where(s => s.IsActive)
                    .ToList();

                return View(model);
            }

            var doctor =
                await _unitOfWork.Doctors.GetByIdAsync(model.Id);

            if (doctor == null)
            {
                return NotFound();
            }

            var existingUser =
                await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null &&
                existingUser.Id != doctor.ApplicationUserId)
            {
                ModelState.AddModelError(
                    "Email",
                    "An account with this email already exists.");

                var specializations =
                    await _unitOfWork.Specializations.GetAllAsync();

                ViewBag.Specializations = specializations
                    .Where(s => s.IsActive)
                    .ToList();

                return View(model);
            }

            doctor.ApplicationUser.FullName = model.FullName;

            var emailResult =
                await _userManager.SetEmailAsync(
                    doctor.ApplicationUser,
                    model.Email);

            if (!emailResult.Succeeded)
            {
                foreach (var error in emailResult.Errors)
                {
                    ModelState.AddModelError(
                        "Email",
                        error.Description);
                }

                var specializations =
                    await _unitOfWork.Specializations.GetAllAsync();

                ViewBag.Specializations = specializations
                    .Where(s => s.IsActive)
                    .ToList();

                return View(model);
            }

            var usernameResult =
                await _userManager.SetUserNameAsync(
                    doctor.ApplicationUser,
                    model.Email);

            if (!usernameResult.Succeeded)
            {
                foreach (var error in usernameResult.Errors)
                {
                    ModelState.AddModelError(
                        "Email",
                        error.Description);
                }

                var specializations =
                    await _unitOfWork.Specializations.GetAllAsync();

                ViewBag.Specializations = specializations
                    .Where(s => s.IsActive)
                    .ToList();

                return View(model);
            }

            doctor.SpecializationId = model.SpecializationId;
            doctor.ConsultationFee = model.ConsultationFee;
            doctor.IsApproved = model.IsApproved;
            doctor.IsActive = model.IsActive;

            await _userManager.UpdateAsync(doctor.ApplicationUser);

            _unitOfWork.Doctors.Update(doctor);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // Approve Doctor
        // =========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var doctor =
                await _unitOfWork.Doctors.GetByIdAsync(id);

            if (doctor == null)
            {
                return NotFound();
            }

            doctor.IsApproved = true;

            _unitOfWork.Doctors.Update(doctor);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        // =========================
        // Toggle Doctor Status
        // =========================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var doctor =
                await _unitOfWork.Doctors.GetByIdAsync(id);

            if (doctor == null)
            {
                return NotFound();
            }

            doctor.IsActive = !doctor.IsActive;

            _unitOfWork.Doctors.Update(doctor);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}