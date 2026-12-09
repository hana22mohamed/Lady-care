
using ladycare.Models;
using ladycare.UnitOfWork.Interfaces;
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
        private readonly IUnitOfWork _unitOfWork;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IUnitOfWork unitOfWork)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _unitOfWork = unitOfWork;
        }

        // GET: Login
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model,
            string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password.");

                return View(model);
            }

            // Verify that the selected role belongs to this user.
            var hasSelectedRole = await _userManager.IsInRoleAsync(
                user,
                model.Role);

            if (!hasSelectedRole)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "You do not have permission to log in using this portal.");

                return View(model);
            }

            // Check Doctor account status and approval.
            if (model.Role == "Doctor")
            {
                var doctor = await _unitOfWork.Doctors
                    .GetByUserIdAsync(user.Id);

                if (doctor == null)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Doctor profile not found. Please contact the administrator.");

                    return View(model);
                }

                if (!doctor.IsActive)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Your account is deactivated. Please contact the administrator.");

                    return View(model);
                }

                if (!doctor.IsApproved)
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "Your account is pending admin approval.");

                    return View(model);
                }
            }

            // Attempt login.
            var result = await _signInManager.PasswordSignInAsync(
                user,
                model.Password,
                model.RememberMe,
                lockoutOnFailure: false);

            if (result.Succeeded)
            {
                // Redirect patients to a requested local URL.
                if (model.Role == "Patient" &&
                    !string.IsNullOrEmpty(returnUrl) &&
                    Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                // Redirect according to the selected role.
                switch (model.Role)
                {
                    case "Admin":
                        return RedirectToAction(
                            "Index",
                            "Dashboard",
                            new { area = "Admin" });

                    case "Doctor":
                        return RedirectToAction(
                            "Index",
                            "Dashboard",
                            new { area = "Doctor" });

                    case "Patient":
                        return RedirectToAction(
                            "Index",
                            "Dashboard",
                            new { area = "Patient" });

                    default:
                        await _signInManager.SignOutAsync();

                        ModelState.AddModelError(
                            string.Empty,
                            "Invalid role.");

                        return View(model);
                }
            }

            if (result.IsLockedOut)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Your account is temporarily locked. Please try again later.");
            }
            else
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Invalid email or password.");
            }

            return View(model);
        }

        // POST: Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            return RedirectToAction("Index", "Home");
        }

        // GET: Register
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // Ensure that the Patient role exists.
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

            // Check whether the email is already registered.
            var existingUser = await _userManager.FindByEmailAsync(
                model.Email);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email is already registered.");

                return View(model);
            }

            // Create the new patient account.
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
                var roleAssignment = await _userManager.AddToRoleAsync(
                    user,
                    "Patient");

                if (roleAssignment.Succeeded)
                {
                    TempData["RegisterSuccess"] =
                        "Account created successfully. Please log in.";

                    return RedirectToAction("Login", "Account");
                }

                // Remove the user if role assignment fails.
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
