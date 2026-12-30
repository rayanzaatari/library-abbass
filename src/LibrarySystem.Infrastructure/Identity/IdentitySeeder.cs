using LibrarySystem.Domain.Constants;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace LibrarySystem.Infrastructure.Identity;

// Runs once at startup. It creates the roles and the first staff accounts
// if they don't exist yet, so running it again changes nothing.
public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IdentitySeeder));

        foreach (var role in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // The emails and passwords come from configuration (user secrets on a
        // developer machine), never from a file in the repository.
        // The Admin is required: without one, nobody can manage the library.
        // The Librarian is optional.
        await SeedUserAsync(userManager, configuration.GetSection("Seed:Admin"), AppRoles.Admin, required: true, logger);
        await SeedUserAsync(userManager, configuration.GetSection("Seed:Librarian"), AppRoles.Librarian, required: false, logger);
    }

    private static async Task SeedUserAsync(
        UserManager<ApplicationUser> userManager, IConfigurationSection section, string role, bool required, ILogger logger)
    {
        var email = section["Email"];
        var password = section["Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            // A required role may skip seeding only if the database already
            // has someone in it (for example, after the first run).
            if (required && (await userManager.GetUsersInRoleAsync(role)).Count == 0)
            {
                throw new InvalidOperationException(
                    $"No {role} account exists. Set {section.Path}:Email and {section.Path}:Password in user secrets, then start the app again.");
            }

            logger.LogWarning("No {Role} account seeded: set {Section}:Email and {Section}:Password in user secrets.",
                role, section.Path, section.Path);
            return;
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is null)
        {
            user = await CreateUserAsync(userManager, email, password, section["FullName"] ?? role);
        }

        if (!await userManager.IsInRoleAsync(user, role))
        {
            await userManager.AddToRoleAsync(user, role);
        }
    }

    private static async Task<ApplicationUser> CreateUserAsync(
        UserManager<ApplicationUser> userManager, string email, string password, string fullName)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = string.Join(" ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not seed the account {email}: {errors}");
        }
        return user;
    }
}
