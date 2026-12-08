using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using TaskManagementSystem.Domain.Entities;

namespace TaskManagementSystem.DAL.Seed;

public static class IdentitySeeder
{
    // Creates the SystemAdmin role and, if a user with adminEmail already exists AND has confirmed the email, gives them the role.
    // Safe to run on every startup. After the role is added the person must sign out and in again.
    public static async Task SeedSystemAdminAsync(IServiceProvider services, string? adminEmail)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roleManager.RoleExistsAsync(SystemRoles.SystemAdmin))
            await roleManager.CreateAsync(new IdentityRole(SystemRoles.SystemAdmin));

        if (string.IsNullOrWhiteSpace(adminEmail)) return;

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.FindByEmailAsync(adminEmail.Trim());
        if (user != null && user.EmailConfirmed && !await userManager.IsInRoleAsync(user, SystemRoles.SystemAdmin))
            await userManager.AddToRoleAsync(user, SystemRoles.SystemAdmin);
    }
}