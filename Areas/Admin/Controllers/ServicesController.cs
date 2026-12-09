using ladycare.Models;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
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
        public async Task<IActionResult> Create(Service model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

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

            model.IsActive = true;
            model.DoctorServices = new List<DoctorService>();

            await _unitOfWork.Services.AddAsync(model);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var service = await _unitOfWork.Services.GetByIdAsync(id);

            if (service == null)
            {
                return NotFound();
            }

            var model = new ServiceEditViewModel
            {
                Id = service.Id,
                Name = service.Name,
                Description = service.Description,
                Price = service.Price
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ServiceEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var service = await _unitOfWork.Services.GetByIdAsync(model.Id);

            if (service == null)
            {
                return NotFound();
            }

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
            {
                return NotFound();
            }

            service.IsActive = !service.IsActive;

            _unitOfWork.Services.Update(service);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}