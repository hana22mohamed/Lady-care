using ladycare.Models;
using ladycare.ViewModels.Account;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ladycare.UnitOfWork.Interfaces;

namespace ladycare.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly IUnitOfWork _unitOfWork;

        public AccountController(
             UserManager<ApplicationUser> userManager,
             SignInManager<ApplicationUser> signInManager,
             IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _unitOfWork = unitOfWork;
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["LoginError"] =
                    "Please enter all required information.";

                return RedirectToAction("Index", "Home");
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                TempData["LoginError"] = "Invalid email or password.";

                return RedirectToAction("Index", "Home");
            }

            if (!await _userManager.IsInRoleAsync(user, model.Role))
            {
                TempData["LoginError"] =
                    $"This account is not registered as a {model.Role}.";

                return RedirectToAction("Index", "Home");
            }

            if (model.Role == "Doctor")
            {
                var doctor = await _unitOfWork.Doctors.GetByUserIdAsync(user.Id);

                if (doctor == null || !doctor.IsActive)
                {
                    TempData["LoginError"] = "Your account is deactivated. Please contact the admin.";
                    return RedirectToAction("Index", "Home");
                }

                if (!doctor.IsApproved)
                {
                    TempData["LoginError"] = "Your account is pending admin approval.";
                    return RedirectToAction("Index", "Home");
                }
            }

            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false);

            if (result.Succeeded)
            {
                if (model.Role == "Admin")
                {
                    return RedirectToAction(
                        "Index",
                        "Dashboard",
                        new { area = "Admin" });
                }

                if (model.Role == "Doctor")
                {
                    return RedirectToAction(
                        "Index",
                        "Dashboard",
                        new { area = "Doctor" });
                }

                if (model.Role == "Patient")
                {
                    return RedirectToAction(
                        "Index",
                        "Dashboard",
                        new { area = "Patient" });
                }
            }

            TempData["LoginError"] = "Invalid email or password.";

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName
            };

            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            return View(model);
        }
    }
}