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

            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")));

            builder.Services.AddScoped<ISpecializationRepository, SpecializationRepository>();

            builder.Services.AddScoped<IDoctorRepository, DoctorRepository>();

            builder.Services.AddScoped<IUnitOfWork, ladycare.UnitOfWork.UnitOfWork>();

            builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
                .AddEntityFrameworkStores<ApplicationDbContext>()
                .AddDefaultTokenProviders();

            builder.Services.AddControllersWithViews();

            var app = builder.Build();

            // Create local Admin account
            using (var scope = app.Services.CreateScope())
            {
                var roleManager = scope.ServiceProvider
                    .GetRequiredService<RoleManager<IdentityRole>>();

                var userManager = scope.ServiceProvider
                    .GetRequiredService<UserManager<ApplicationUser>>();

                if (!await roleManager.RoleExistsAsync("Admin"))
                {
                    var roleResult = await roleManager.CreateAsync(
                        new IdentityRole("Admin"));

                    if (!roleResult.Succeeded)
                        throw new Exception(string.Join(", ",
                            roleResult.Errors.Select(e => e.Description)));
                }

                if (!await roleManager.RoleExistsAsync("DOCTOR"))
                {
                    await roleManager.CreateAsync(new IdentityRole("DOCTOR"));
                }

                if (!await roleManager.RoleExistsAsync("Patient"))
                {
                    await roleManager.CreateAsync(new IdentityRole("Patient"));
                }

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

                if (!await userManager.IsInRoleAsync(admin, "Admin"))
                {
                    var roleResult = await userManager.AddToRoleAsync(
                        admin, "Admin");

                    if (!roleResult.Succeeded)
                        throw new Exception(string.Join(", ",
                            roleResult.Errors.Select(e => e.Description)));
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