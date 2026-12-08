using ladycare.Models;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class PatientsController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public PatientsController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            var patients = new List<PatientViewModel>();

            if (await _roleManager.RoleExistsAsync("Patient"))
            {
                var users = await _userManager.GetUsersInRoleAsync("Patient");

                foreach (var user in users)
                {
                    var isLocked = await _userManager.IsLockedOutAsync(user);

                    patients.Add(new PatientViewModel
                    {
                        Id = user.Id,
                        FullName = user.FullName ?? "",
                        Email = user.Email ?? "",
                        PhoneNumber = user.PhoneNumber,
                        IsLockedOut = isLocked
                    });
                }
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim();

                patients = patients.Where(p =>
                    p.FullName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                    p.Email.Contains(search, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            ViewBag.Search = search;

            return View(patients);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null ||
                !await _userManager.IsInRoleAsync(user, "Patient"))
            {
                return NotFound();
            }

            var model = new PatientViewModel
            {
                Id = user.Id,
                FullName = user.FullName ?? "",
                Email = user.Email ?? "",
                PhoneNumber = user.PhoneNumber,
                IsLockedOut = await _userManager.IsLockedOutAsync(user)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user == null ||
                !await _userManager.IsInRoleAsync(user, "Patient"))
            {
                return NotFound();
            }

            var isLocked = await _userManager.IsLockedOutAsync(user);

            await _userManager.SetLockoutEnabledAsync(user, true);

            if (isLocked)
            {
                await _userManager.SetLockoutEndDateAsync(user, null);
            }
            else
            {
                await _userManager.SetLockoutEndDateAsync(
                    user, DateTimeOffset.UtcNow.AddYears(100));
            }

            return RedirectToAction(nameof(Index));
        }
    }
}