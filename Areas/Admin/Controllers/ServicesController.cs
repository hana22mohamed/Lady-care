
using System;
using System.IO;
using ladycare.Models;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ServicesController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IWebHostEnvironment _environment;

        private const long MaxImageSize = 5 * 1024 * 1024;

        private readonly string[] _allowedExtensions =
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        public ServicesController(
            IUnitOfWork unitOfWork,
            IWebHostEnvironment environment)
        {
            _unitOfWork = unitOfWork;
            _environment = environment;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var services = await _unitOfWork.Services.GetAllAsync();
            return View(services);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Service model,
            IFormFile? imageFile)
        {
            if (imageFile != null && imageFile.Length > 0)
            {
                ValidateImage(imageFile, "imageFile");
            }

            if (!ModelState.IsValid)
                return View(model);

            model.Name = model.Name.Trim();

            var exists = await _unitOfWork.Services
                .ExistsByNameAsync(model.Name);

            if (exists)
            {
                ModelState.AddModelError(
                    "Name",
                    "A service with this name already exists.");

                return View(model);
            }

            if (imageFile != null && imageFile.Length > 0)
            {
                model.ImageUrl = await SaveImageAsync(imageFile);
            }

            model.IsActive = true;
            model.DoctorServices = new System.Collections.Generic.List<DoctorService>();

            await _unitOfWork.Services.AddAsync(model);
            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var service = await _unitOfWork.Services.GetByIdAsync(id);

            if (service == null)
                return NotFound();

            var model = new ServiceEditViewModel
            {
                Id = service.Id,
                Name = service.Name,
                Description = service.Description,
                Price = service.Price,
                ImageUrl = service.ImageUrl
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            ServiceEditViewModel model)
        {
            var service = await _unitOfWork.Services.GetByIdAsync(model.Id);

            if (service == null)
                return NotFound();

            model.ImageUrl = service.ImageUrl;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                ValidateImage(model.ImageFile, nameof(model.ImageFile));
            }

            if (!ModelState.IsValid)
                return View(model);

            model.Name = model.Name.Trim();

            var exists = await _unitOfWork.Services
                .ExistsByNameAsync(model.Name, model.Id);

            if (exists)
            {
                ModelState.AddModelError(
                    "Name",
                    "A service with this name already exists.");

                return View(model);
            }

            service.Name = model.Name;
            service.Description = model.Description;
            service.Price = model.Price;

            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                var oldImage = service.ImageUrl;

                service.ImageUrl = await SaveImageAsync(model.ImageFile);

                DeleteImage(oldImage);
            }
            else if (model.RemoveImage)
            {
                DeleteImage(service.ImageUrl);
                service.ImageUrl = null;
            }

            _unitOfWork.Services.Update(service);
            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var service = await _unitOfWork.Services.GetByIdAsync(id);

            if (service == null)
                return NotFound();

            service.IsActive = !service.IsActive;

            _unitOfWork.Services.Update(service);
            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        private void ValidateImage(IFormFile image, string fieldName)
        {
            var extension = Path.GetExtension(image.FileName).ToLowerInvariant();

            if (!_allowedExtensions.Contains(extension))
            {
                ModelState.AddModelError(
                    fieldName,
                    "Only JPG, JPEG, PNG, and WEBP images are allowed.");
            }

            if (image.Length > MaxImageSize)
            {
                ModelState.AddModelError(
                    fieldName,
                    "The image size must not exceed 5 MB.");
            }
        }

        private async Task<string> SaveImageAsync(IFormFile image)
        {
            var uploadsFolder = Path.Combine(
                _environment.WebRootPath,
                "images",
                "services");

            Directory.CreateDirectory(uploadsFolder);

            var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid()}{extension}";

            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await image.CopyToAsync(stream);
            }

            return $"/images/services/{fileName}";
        }

        private void DeleteImage(string? imageUrl)
        {
            if (string.IsNullOrWhiteSpace(imageUrl))
                return;

            var fileName = Path.GetFileName(imageUrl);

            if (string.IsNullOrWhiteSpace(fileName))
                return;

            var uploadsFolder = Path.GetFullPath(
                Path.Combine(_environment.WebRootPath, "images", "services"));

            var filePath = Path.GetFullPath(
                Path.Combine(uploadsFolder, fileName));

            if (!filePath.StartsWith(
                    uploadsFolder + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
                return;

            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }
    }
}
