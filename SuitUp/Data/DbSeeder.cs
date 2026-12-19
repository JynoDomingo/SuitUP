using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SuitUp.Models;

namespace SuitUp.Data;

public static class DbSeeder
{
    public const string AdminEmail = "admin@suitup.com";
    public const string AdminPassword = "Admin@12345";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<ApplicationDbContext>();
        await db.Database.MigrateAsync();

        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        foreach (var role in new[] { "Admin", "Client" })
        {
            if (!await roleManager.RoleExistsAsync(role))
                await roleManager.CreateAsync(new IdentityRole(role));
        }

        if (await userManager.FindByEmailAsync(AdminEmail) == null)
        {
            var admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                FullName = "SuitUp Administrator",
                PhoneNumber = "09123456789",
                Address = "SuitUp Boutique"
            };
            var result = await userManager.CreateAsync(admin, AdminPassword);
            if (result.Succeeded) await userManager.AddToRoleAsync(admin, "Admin");
        }

        if (!await db.Suits.AnyAsync())
        {
            db.Suits.AddRange(
                new Suit { SuitName = "Classic Black Tuxedo", BasePrice = 1500m },
                new Suit { SuitName = "Navy Blue Three-Piece", BasePrice = 1800m },
                new Suit { SuitName = "Charcoal Slim Fit", BasePrice = 1200m });
            await db.SaveChangesAsync();
        }
    }
}
