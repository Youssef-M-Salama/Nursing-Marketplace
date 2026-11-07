using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NursingMarketplace.Business.Common;
using NursingMarketplace.Business.Entities;

namespace NursingMarketplace.Api.Data;

public static class SeedAdmin
{
    public static async Task SeedAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        var logger = services
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("SeedAdmin");

        var userManager =
            services.GetRequiredService<UserManager<ApplicationUser>>();

        var roleManager =
            services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        var configuration = services.GetRequiredService<IConfiguration>();

        await EnsureRolesAsync(roleManager, logger);

        if (!configuration.GetValue("InitialAdmin:Enabled", true))
        {
            logger.LogInformation("Initial admin seeding is disabled.");
            return;
        }

        const string adminRole = AppRoles.Admin;

        var adminEmail = configuration["InitialAdmin:Email"]
            ?? throw new InvalidOperationException(
                "InitialAdmin:Email is missing.");

        var adminPassword = configuration["InitialAdmin:Password"]
            ?? throw new InvalidOperationException(
                "InitialAdmin:Password is missing.");

        var adminFullName = configuration["InitialAdmin:FullName"]
            ?? throw new InvalidOperationException(
                "InitialAdmin:FullName is missing.");

        var adminPhone = PhoneNumber.Normalize(
            configuration["InitialAdmin:PhoneNumber"]
            ?? throw new InvalidOperationException(
                "InitialAdmin:PhoneNumber is missing."));

        var admin = await userManager.FindByEmailAsync(adminEmail);

        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = adminPhone,
                Email = adminEmail,
                EmailConfirmed = true,
                FullName = adminFullName,
                PhoneNumber = adminPhone,
                PhoneNumberConfirmed = true,
                IsActive = true
            };

            var createResult = await userManager.CreateAsync(
                admin, adminPassword);

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to create the initial admin: "
                    + string.Join(", ",
                        createResult.Errors.Select(e => e.Description)));
            }

            logger.LogInformation("Initial admin user created.");
        }
        else
        {
            var changed = false;

            if (!admin.EmailConfirmed)
            {
                admin.EmailConfirmed = true;
                changed = true;
            }

            if (!admin.PhoneNumberConfirmed)
            {
                admin.PhoneNumberConfirmed = true;
                changed = true;
            }

            if (!admin.IsActive)
            {
                admin.IsActive = true;
                changed = true;
            }

            if (!admin.LockoutEnabled)
            {
                admin.LockoutEnabled = true;
                changed = true;
            }

            if (changed)
            {
                var updateResult = await userManager.UpdateAsync(admin);

                if (!updateResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        "Unable to update the initial admin: "
                        + string.Join(", ",
                            updateResult.Errors.Select(e => e.Description)));
                }
            }

            logger.LogInformation("Initial admin user already exists.");
        }

        if (!await userManager.IsInRoleAsync(admin, adminRole))
        {
            var roleResult = await userManager.AddToRoleAsync(
                admin, adminRole);

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Unable to assign the Admin role: "
                    + string.Join(", ",
                        roleResult.Errors.Select(e => e.Description)));
            }

            logger.LogInformation("Admin role assigned to the initial admin.");
        }
    }

    private static async Task EnsureRolesAsync(
        RoleManager<IdentityRole<Guid>> roleManager,
        ILogger logger)
    {
        foreach (var role in new[]
                 {
                     AppRoles.Client,
                     AppRoles.Nurse,
                     AppRoles.Admin
                 })
        {
            if (await roleManager.RoleExistsAsync(role))
            {
                continue;
            }

            var result = await roleManager.CreateAsync(
                new IdentityRole<Guid>(role));

            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Unable to create role '{role}': "
                    + string.Join(", ",
                        result.Errors.Select(e => e.Description)));
            }

            logger.LogInformation("Role {Role} created.", role);
        }
    }
}
