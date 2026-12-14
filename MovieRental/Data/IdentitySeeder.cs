using Microsoft.AspNetCore.Identity;
using MovieRental.Models;

namespace MovieRental.Data;

// Crée au démarrage les rôles et le compte administrateur s'ils sont absents.
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        // Les managers sont scoped : hors requête HTTP, il faut ouvrir une portée soi-même.
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(IdentitySeeder));

        foreach (var role in new[] { Roles.Admin, Roles.Customer })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                EnsureSucceeded(await roleManager.CreateAsync(new IdentityRole(role)));
            }
        }

        // L'e-mail et la ville viennent d'appsettings.json. Le mot de passe vient des User Secrets
        // (AdminUser:Password) ou de la variable d'environnement AdminUser__Password.
        var email = configuration["AdminUser:Email"];
        var password = configuration["AdminUser:Password"];
        if (string.IsNullOrWhiteSpace(email)) return;

        var admin = await userManager.FindByEmailAsync(email);
        if (admin is null)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("Compte administrateur non créé : AdminUser:Password n'est pas configuré.");
                return;
            }

            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                City = configuration["AdminUser:City"] ?? ""
            };
            EnsureSucceeded(await userManager.CreateAsync(admin, password));
            EnsureSucceeded(await userManager.AddToRoleAsync(admin, Roles.Admin));
        }
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Description)));
        }
    }
}
