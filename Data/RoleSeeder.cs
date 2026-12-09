using Microsoft.AspNetCore.Identity;

namespace ladycare.Data
{
    public static class RoleSeeder
    {
        private static readonly string[] Roles = { "Patient" };

        public static async Task SeedRolesAsync(IServiceProvider services)
        {
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in Roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }
        }
    }
}