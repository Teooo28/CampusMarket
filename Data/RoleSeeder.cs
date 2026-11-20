using CampusMarket.Models;
using Microsoft.AspNetCore.Identity;

namespace CampusMarket.Data;

// Seeds the initial roles and the default admin account. Safe to run on every startup (idempotent).
public static class RoleSeeder
{
    public static async Task SeedRolesAsync(IServiceProvider services)
    {
        // RoleManager creates and checks roles stored in the AspNetRoles table.
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        string[] roles = { AppRoles.Admin, AppRoles.User, AppRoles.Seller };

        // Create only the roles that do not exist yet, so restarting the app never creates duplicates.
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    public static async Task SeedAdminAsync(IServiceProvider services)
    {
        // UserManager creates users and assigns roles to them.
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        // Admin credentials come from appsettings.json (section "AdminUser"); skip seeding if they are missing.
        var email = config["AdminUser:Email"];
        var password = config["AdminUser:Password"];
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            return;
        }

        // Create the admin user only if it does not exist yet.
        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            // Mark the email as confirmed so the seeded admin can log in without any email flow.
            admin = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = "Administrator" };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                return;
            }
        }

        // Make sure the admin user has the Admin role.
        if (!await userManager.IsInRoleAsync(admin, AppRoles.Admin))
        {
            await userManager.AddToRoleAsync(admin, AppRoles.Admin);
        }
    }
}