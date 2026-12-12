using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RestoManager.Models;

namespace RestoManager.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
        await context.Database.MigrateAsync();

        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        var userManager = serviceProvider.GetRequiredService<UserManager<User>>();
        const string adminEmail = "admin@restomanager.com";
        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);

        if (existingAdmin is null)
        {
            var admin = new User
            {
                UserName = adminEmail,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = "Administrateur Principal",
                Role = AppRoles.Administrateur,
                IsActive = true
            };

            var result = await userManager.CreateAsync(admin, "Admin@2026!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, AppRoles.Administrateur);
            }
        }
    }
}
