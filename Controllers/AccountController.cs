
using ladycare.Models;
using ladycare.ViewModels.Account;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ladycare.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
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

            // Check if Patient role exists
            if (!await _roleManager.RoleExistsAsync("Patient"))
            {
                var roleResult = await _roleManager.CreateAsync(
                    new IdentityRole("Patient"));

                if (!roleResult.Succeeded)
                {
                    foreach (var error in roleResult.Errors)
                    {
                        ModelState.AddModelError(
                            string.Empty,
                            error.Description);
                    }

                    return View(model);
                }
            }
            var existingUser = await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email is already registered.");

                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName,
                PhoneNumber = model.PhoneNumber

            };

            var result = await _userManager.CreateAsync(
                user,
                model.Password);

            if (result.Succeeded)
            {
                // Assign Patient role to the new user
                var roleAssignment = await _userManager.AddToRoleAsync(
                    user,
                    "Patient");

                if (roleAssignment.Succeeded)
                {
                    TempData["RegisterSuccess"] =
                       "Account created successfully. Please log in.";

                    return RedirectToAction("Index", "Home");
                }

                // Delete account if role assignment fails
                await _userManager.DeleteAsync(user);

                foreach (var error in roleAssignment.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        error.Description);
                }

                return View(model);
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
