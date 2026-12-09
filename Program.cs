
using System;
using System.Linq;
using System.Threading.Tasks;
using ladycare.Data;
using ladycare.Models;
using ladycare.Repositories.Implementations;
using ladycare.Repositories.Interfaces;
using ladycare.UnitOfWork.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ladycare
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Database
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")));

            // Repositories
            builder.Services.AddScoped<
                ISpecializationRepository,
                SpecializationRepository>();

            builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();

            // Unit of Work
            builder.Services.AddScoped<
                IUnitOfWork,
                ladycare.UnitOfWork.UnitOfWork>();

            // Identity
            builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/";
                options.AccessDeniedPath = "/";
            });

            // Authentication cookie
            builder.Services.ConfigureApplicationCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/Login";
            });

            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // Seed roles and create the local Admin account
            using (var scope = app.Services.CreateScope())
            {
                var services = scope.ServiceProvider;

                // Create roles using the existing RoleSeeder
                await RoleSeeder.SeedRolesAsync(services);

                var roleManager = services
                    .GetRequiredService<RoleManager<IdentityRole>>();

                var userManager = services
                    .GetRequiredService<UserManager<ApplicationUser>>();

                // Ensure required roles exist
                string[] requiredRoles = { "Admin", "DOCTOR", "Patient" };

                foreach (var role in requiredRoles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        var result = await roleManager.CreateAsync(
                            new IdentityRole(role));

                        if (!result.Succeeded)
                        {
                            throw new Exception(string.Join(", ",
                                result.Errors.Select(e => e.Description)));
                        }
                    }
                }

                // Create local Admin account
                var email = "admin@ladycare.com";

                var admin = await userManager.FindByEmailAsync(email);

                if (admin == null)
                {
                    admin = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        FullName = "Local Admin",
                        EmailConfirmed = true
                    };

                    var result = await userManager.CreateAsync(
                        admin, "Admin@12345");

                    if (!result.Succeeded)
                    {
                        throw new Exception(string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                    }
                }

                // Assign Admin role
                if (!await userManager.IsInRoleAsync(admin, "Admin"))
                {
                    var result = await userManager.AddToRoleAsync(
                        admin, "Admin");

                    if (!result.Succeeded)
                    {
                        throw new Exception(string.Join(", ",
                            result.Errors.Select(e => e.Description)));
                    }
                }
            }

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapStaticAssets();

            app.MapControllerRoute(
                name: "areas",
                pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");

            app.Run();
        }
    }
}
