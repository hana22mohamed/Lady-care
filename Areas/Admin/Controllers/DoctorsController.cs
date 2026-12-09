
using System;
using System.IO;
using ladycare.Models;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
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
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IWebHostEnvironment _environment;

        private const long MaxFileSize = 2 * 1024 * 1024;

        private readonly string[] _allowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public DoctorsController(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IWebHostEnvironment environment)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _roleManager = roleManager;
            _environment = environment;
        }

        // Doctors List
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctors = await _unitOfWork.Doctors.GetAllAsync();

            return View(doctors);
        }

        // Create Doctor - GET
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadSpecializationsAsync();

            return View();
        }

        // Create Doctor - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            DoctorCreateViewModel model)
        {
            if (!ValidatePhoto(model.ProfilePhoto))
            {
                await LoadSpecializationsAsync();
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                await LoadSpecializationsAsync();
                return View(model);
            }

            var existingUser =
                await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "An account with this email already exists.");

                await LoadSpecializationsAsync();
                return View(model);
            }

            // Ensure Doctor role exists.
            if (!await _roleManager.RoleExistsAsync("Doctor"))
            {
                var roleResult = await _roleManager.CreateAsync(
                    new IdentityRole("Doctor"));

                if (!roleResult.Succeeded)
                {
                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    await LoadSpecializationsAsync();
                    return View(model);
                }
            }

            // Create Identity user.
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

                await LoadSpecializationsAsync();
                return View(model);
            }

            // Assign Doctor role.
            var roleAssignment = await _userManager.AddToRoleAsync(
                user,
                "Doctor");

            if (!roleAssignment.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleAssignment.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                await LoadSpecializationsAsync();
                return View(model);
            }

            // Save uploaded photo.
            string? imageUrl = null;

            if (model.ProfilePhoto != null)
            {
                imageUrl = await SaveDoctorPhotoAsync(
                    model.ProfilePhoto);
            }

            // Create linked Doctor profile.
            var doctor = new Doctor
            {
                ApplicationUserId = user.Id,
                SpecializationId = model.SpecializationId,
                ConsultationFee = model.ConsultationFee,
                IsApproved = false,
                IsActive = true,
                ImageUrl = imageUrl
            };

            await _unitOfWork.Doctors.AddAsync(doctor);
            await _unitOfWork.SaveAsync();

            TempData["Success"] =
                "Doctor account created successfully. Approve the doctor before login.";

            return RedirectToAction(nameof(Index));
        }

        // Edit Doctor - GET
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var doctor =
                await _unitOfWork.Doctors.GetByIdAsync(id);

            if (doctor == null)
            {
                return NotFound();
            }

            await LoadSpecializationsAsync();

            var model = new DoctorEditViewModel
            {
                Id = doctor.Id,
                FullName = doctor.ApplicationUser.FullName,
                Email = doctor.ApplicationUser.Email!,
                SpecializationId = doctor.SpecializationId,
                ConsultationFee = doctor.ConsultationFee,
                IsApproved = doctor.IsApproved,
                IsActive = doctor.IsActive,
                ImageUrl = doctor.ImageUrl
            };

            return View(model);
        }

        // Edit Doctor - POST
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            DoctorEditViewModel model)
        {
            if (!ValidatePhoto(model.ProfilePhoto))
            {
                await LoadSpecializationsAsync();

                var currentDoctor =
                    await _unitOfWork.Doctors.GetByIdAsync(model.Id);

                model.ImageUrl = currentDoctor?.ImageUrl;

                return View(model);
            }

            if (!ModelState.IsValid)
            {
                await LoadSpecializationsAsync();

                var currentDoctor =
                    await _unitOfWork.Doctors.GetByIdAsync(model.Id);

                model.ImageUrl = currentDoctor?.ImageUrl;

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
                    nameof(model.Email),
                    "An account with this email already exists.");

                await LoadSpecializationsAsync();
                model.ImageUrl = doctor.ImageUrl;

                return View(model);
            }

            // Update user information.
            doctor.ApplicationUser.FullName = model.FullName;

            var emailResult = await _userManager.SetEmailAsync(
                doctor.ApplicationUser,
                model.Email);

            if (!emailResult.Succeeded)
            {
                foreach (var error in emailResult.Errors)
                {
                    ModelState.AddModelError(
                        nameof(model.Email),
                        error.Description);
                }

                await LoadSpecializationsAsync();
                model.ImageUrl = doctor.ImageUrl;

                return View(model);
            }

            var usernameResult = await _userManager.SetUserNameAsync(
                doctor.ApplicationUser,
                model.Email);

            if (!usernameResult.Succeeded)
            {
                foreach (var error in usernameResult.Errors)
                {
                    ModelState.AddModelError(
                        nameof(model.Email),
                        error.Description);
                }

                await LoadSpecializationsAsync();
                model.ImageUrl = doctor.ImageUrl;

                return View(model);
            }

            // Update Doctor information.
            doctor.SpecializationId = model.SpecializationId;
            doctor.ConsultationFee = model.ConsultationFee;
            doctor.IsApproved = model.IsApproved;
            doctor.IsActive = model.IsActive;

            // Replace photo only if a new one was uploaded.
            if (model.ProfilePhoto != null)
            {
                string? oldImageUrl = doctor.ImageUrl;

                doctor.ImageUrl = await SaveDoctorPhotoAsync(
                    model.ProfilePhoto);

                DeleteDoctorPhoto(oldImageUrl);
            }

            await _userManager.UpdateAsync(doctor.ApplicationUser);

            _unitOfWork.Doctors.Update(doctor);

            await _unitOfWork.SaveAsync();

            TempData["Success"] = "Doctor information updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // Approve Doctor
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

        // Toggle Doctor Active Status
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

        // Validate uploaded photo.
        private bool ValidatePhoto(
            Microsoft.AspNetCore.Http.IFormFile? photo)
        {
            if (photo == null || photo.Length == 0)
            {
                return true;
            }

            if (photo.Length > MaxFileSize)
            {
                ModelState.AddModelError(
                    nameof(DoctorCreateViewModel.ProfilePhoto),
                    "Photo size must not exceed 2 MB.");

                return false;
            }

            string extension =
                Path.GetExtension(photo.FileName).ToLowerInvariant();

            if (!_allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(
                    "ProfilePhoto",
                    "Only JPG, JPEG, PNG, and WEBP images are allowed.");

                return false;
            }

            var allowedContentTypes = new[]
            {
                "image/jpeg",
                "image/png",
                "image/webp"
            };

            if (!allowedContentTypes.Contains(photo.ContentType.ToLowerInvariant()))
            {
                ModelState.AddModelError(
                    "ProfilePhoto",
                    "The uploaded file must be a valid image.");

                return false;
            }

            return true;
        }

        // Save photo inside wwwroot/images/doctors.
        private async Task<string> SaveDoctorPhotoAsync(
            Microsoft.AspNetCore.Http.IFormFile photo)
        {
            string folderPath = Path.Combine(
                _environment.WebRootPath,
                "images",
                "doctors");

            Directory.CreateDirectory(folderPath);

            string extension =
                Path.GetExtension(photo.FileName).ToLowerInvariant();

            string fileName = $"{Guid.NewGuid()}{extension}";

            string filePath = Path.Combine(folderPath, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await photo.CopyToAsync(stream);
            }

            return $"/images/doctors/{fileName}";
        }

        // Delete an old photo only if it belongs to our upload folder.
        private void DeleteDoctorPhoto(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) ||
                !imageUrl.StartsWith(
                    "/images/doctors/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string fileName = Path.GetFileName(imageUrl);

            if (string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            string filePath = Path.Combine(
                _environment.WebRootPath,
                "images",
                "doctors",
                fileName);

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }

        // Load active specializations.
        private async Task LoadSpecializationsAsync()
        {
            var specializations =
                await _unitOfWork.Specializations.GetAllAsync();

            ViewBag.Specializations = specializations
                .Where(s => s.IsActive)
                .ToList();
        }
    }
}
