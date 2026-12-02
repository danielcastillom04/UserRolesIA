using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UserRolesIA.Data;
using UserRolesIA.Models;

namespace UserRolesIA.Services;

public class SeedService(
    AppDbContext dbContext,
    RoleManager<IdentityRole> roleManager,
    UserManager<Users> userManager,
    IConfiguration configuration,
    ILogger<SeedService> logger)
{
    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await dbContext.Database.MigrateAsync(cancellationToken);

        foreach (var roleName in new[] { "Admin", "User" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var roleResult = await roleManager.CreateAsync(new IdentityRole(roleName));
                EnsureSuccess(roleResult, $"No se pudo crear el rol {roleName}.");
            }
        }

        const string adminEmail = "admin@codehub.com";
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin is null)
        {
            var password = configuration["Seed:AdminPassword"];
            if (string.IsNullOrWhiteSpace(password) || password.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase))
            {
                logger.LogWarning("No se creó el administrador inicial. Configure Seed:AdminPassword mediante user-secrets o una variable de entorno.");
                return;
            }

            admin = new Users
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Code Hub",
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
            var createResult = await userManager.CreateAsync(admin, password);
            EnsureSuccess(createResult, "No se pudo crear el administrador inicial.");
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            var addRoleResult = await userManager.AddToRoleAsync(admin, "Admin");
            EnsureSuccess(addRoleResult, "No se pudo asignar el rol Admin al usuario inicial.");
        }
    }

    private static void EnsureSuccess(IdentityResult result, string message)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException($"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
    }
}
