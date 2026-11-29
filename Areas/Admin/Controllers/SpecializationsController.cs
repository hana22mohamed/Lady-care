using ladycare.Models;
using ladycare.Repositories.Interfaces;
using ladycare.UnitOfWork.Interfaces;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SpecializationsController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;

        public SpecializationsController(IUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var specializations =
                await _unitOfWork.Specializations.GetAllAsync();

            return View(specializations);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Specialization model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var exists =
                await _unitOfWork.Specializations
                    .ExistsByNameAsync(model.Name);

            if (exists)
            {
                ModelState.AddModelError(
                    "Name",
                    "A specialization with this name already exists.");

                return View(model);
            }

            model.IsActive = true;

            await _unitOfWork.Specializations.AddAsync(model);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var specialization =
                await _unitOfWork.Specializations.GetByIdAsync(id);

            if (specialization == null)
            {
                return NotFound();
            }

            var model = new SpecializationEditViewModel
            {
                Id = specialization.Id,
                Name = specialization.Name
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            SpecializationEditViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var specialization =
                await _unitOfWork.Specializations.GetByIdAsync(model.Id);

            if (specialization == null)
            {
                return NotFound();
            }

            var exists =
    await _unitOfWork.Specializations
        .ExistsByNameAsync(model.Name, model.Id);

            if (exists)
            {
                ModelState.AddModelError(
                    "Name",
                    "A specialization with this name already exists.");

                return View(model);
            }
            specialization.Name = model.Name.Trim();

            _unitOfWork.Specializations.Update(specialization);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var specialization =
                await _unitOfWork.Specializations.GetByIdAsync(id);

            if (specialization == null)
            {
                return NotFound();
            }

            specialization.IsActive = !specialization.IsActive;

            _unitOfWork.Specializations.Update(specialization);

            await _unitOfWork.SaveAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}