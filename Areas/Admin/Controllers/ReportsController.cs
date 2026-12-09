using ladycare.Data;
using ladycare.Models;
using ladycare.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ladycare.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public ReportsController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new ReportViewModel();

            // Patients
            if (await _roleManager.RoleExistsAsync("Patient"))
            {
                var patients =
                    await _userManager.GetUsersInRoleAsync("Patient");

                model.TotalPatients = patients.Count;
            }

            // Doctors
            model.TotalDoctors = await _context.Doctors.CountAsync();

            model.ApprovedDoctors = await _context.Doctors
                .CountAsync(d => d.IsApproved);

            // Services
            model.TotalServices = await _context.Services.CountAsync();

            model.ActiveServices = await _context.Services
                .CountAsync(s => s.IsActive);

            // Appointments
            model.TotalAppointments =
                await _context.Appointments.CountAsync();

            model.PendingAppointments =
                await _context.Appointments.CountAsync(
                    a => a.Status == "Pending");

            model.ConfirmedAppointments =
                await _context.Appointments.CountAsync(
                    a => a.Status == "Confirmed");

            model.CompletedAppointments =
                await _context.Appointments.CountAsync(
                    a => a.Status == "Completed");

            model.CancelledAppointments =
                await _context.Appointments.CountAsync(
                    a => a.Status == "Cancelled");

            return View(
                "~/Areas/Admin/Views/Reports/Index.cshtml",
                model);
        }
    }
}