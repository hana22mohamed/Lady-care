
using ladycare.Data;
using ladycare.Models;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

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
        private readonly ApplicationDbContext _context;

        private const long MaxFileSize = 2 * 1024 * 1024;

        private readonly string[] _allowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public DoctorsController(
            IUnitOfWork unitOfWork,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IWebHostEnvironment environment,
            ApplicationDbContext context)
        {
            _unitOfWork = unitOfWork;
            _userManager = userManager;
            _roleManager = roleManager;
            _environment = environment;
            _context = context;
        }

        // =========================================
        // DOCTORS LIST
        // =========================================

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var doctors = await _unitOfWork.Doctors.GetAllAsync();

            return View(doctors);
        }

        // =========================================
        // CREATE DOCTOR
        // =========================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadSpecializationsAsync();

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DoctorCreateViewModel model)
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

        // =========================================
        // EDIT DOCTOR
        // =========================================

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

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(DoctorEditViewModel model)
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

            TempData["Success"] =
                "Doctor information updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================
        // APPROVE DOCTOR
        // =========================================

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

        // =========================================
        // TOGGLE DOCTOR STATUS
        // =========================================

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

        // =========================================
        // MANAGE DOCTOR SERVICES
        // =========================================

        [HttpGet]
        public async Task<IActionResult> ManageServices(int id)
        {
            var model = await BuildDoctorServicesModelAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageServices(
            DoctorServicesViewModel model)
        {
            var doctorExists = await _context.Doctors
                .AnyAsync(d => d.Id == model.DoctorId);

            if (!doctorExists)
            {
                return NotFound();
            }

            if (model.Services == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "No services were submitted.");
            }
            else if (model.Services
                .GroupBy(s => s.ServiceId)
                .Any(g => g.Count() > 1))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Duplicate services were submitted.");
            }

            if (!ModelState.IsValid)
            {
                var invalidModel =
                    await BuildDoctorServicesModelAsync(model.DoctorId);

                if (invalidModel == null)
                {
                    return NotFound();
                }

                // Preserve submitted prices and selections.
                foreach (var item in invalidModel.Services)
                {
                    var submitted = model.Services?
                        .FirstOrDefault(s => s.ServiceId == item.ServiceId);

                    if (submitted != null)
                    {
                        item.Price = submitted.Price;
                        item.IsAssigned = submitted.IsAssigned;
                    }
                }

                return View(invalidModel);
            }

            var serviceIds = model.Services!
                .Select(s => s.ServiceId)
                .Distinct()
                .ToList();

            var clinicServices = await _context.Services
                .Where(s => serviceIds.Contains(s.Id))
                .ToListAsync();

            var assignments = await _context.DoctorServices
                .Where(ds => ds.DoctorId == model.DoctorId)
                .ToListAsync();

            foreach (var item in model.Services)
            {
                var service = clinicServices
                    .FirstOrDefault(s => s.Id == item.ServiceId);

                // Ignore invalid service IDs.
                if (service == null)
                {
                    continue;
                }

                // Do not modify assignments of inactive clinic services.
                if (!service.IsActive)
                {
                    continue;
                }

                var assignment = assignments
                    .FirstOrDefault(ds => ds.ServiceId == item.ServiceId);

                if (item.IsAssigned)
                {
                    if (assignment == null)
                    {
                        assignment = new DoctorService
                        {
                            DoctorId = model.DoctorId,
                            ServiceId = item.ServiceId,
                            Price = item.Price,
                            IsActive = true
                        };

                        _context.DoctorServices.Add(assignment);
                    }
                    else
                    {
                        assignment.Price = item.Price;
                        assignment.IsActive = true;
                    }
                }
                else if (assignment != null)
                {
                    assignment.IsActive = false;
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] =
                "Doctor services updated successfully.";

            return RedirectToAction(
                nameof(ManageServices),
                new { id = model.DoctorId });
        }

        // Build Manage Services ViewModel.
        private async Task<DoctorServicesViewModel?>
            BuildDoctorServicesModelAsync(int doctorId)
        {
            var doctor = await _context.Doctors
                .Include(d => d.ApplicationUser)
                .FirstOrDefaultAsync(d => d.Id == doctorId);

            if (doctor == null)
            {
                return null;
            }

            var services = await _context.Services
                .OrderBy(s => s.Name)
                .ToListAsync();

            var assignments = await _context.DoctorServices
                .Where(ds => ds.DoctorId == doctorId)
                .ToDictionaryAsync(ds => ds.ServiceId);

            var model = new DoctorServicesViewModel
            {
                DoctorId = doctor.Id,
                DoctorName = doctor.ApplicationUser.FullName
            };

            foreach (var service in services)
            {
                assignments.TryGetValue(
                    service.Id,
                    out var assignment);

                model.Services.Add(
                    new ladycare.ViewModels.Admin.DoctorServiceItemViewModel
                    {
                        ServiceId = service.Id,
                        ServiceName = service.Name,
                        Description = service.Description,
                        IsClinicServiceActive = service.IsActive,
                        IsAssigned = assignment?.IsActive == true,
                        Price = assignment?.Price ?? 0
                    });
            }

            return model;
        }

        // =========================================
        // PHOTO METHODS
        // =========================================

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

            if (!allowedContentTypes.Contains(
                photo.ContentType.ToLowerInvariant()))
            {
                ModelState.AddModelError(
                    "ProfilePhoto",
                    "The uploaded file must be a valid image.");

                return false;
            }

            return true;
        }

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

        // =========================================
        // LOAD SPECIALIZATIONS
        // =========================================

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
