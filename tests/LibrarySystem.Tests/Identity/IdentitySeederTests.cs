using LibrarySystem.Domain.Constants;
using LibrarySystem.Infrastructure.Identity;
using LibrarySystem.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibrarySystem.Tests.Identity;

public class IdentitySeederTests
{
    private const string AdminEmail = "admin@test.local";
    private const string AdminPassword = "Admin#2026x";

    // Builds the same Identity services as Program.cs, but on an in-memory
    // database, so the test needs no SQL Server.
    private static ServiceProvider BuildServices(Dictionary<string, string?> settings)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build());
        services.AddDbContext<LibraryDbContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddIdentityCore<ApplicationUser>()
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<LibraryDbContext>();
        return services.BuildServiceProvider();
    }

    private static Dictionary<string, string?> AdminSettings() => new()
    {
        ["Seed:Admin:Email"] = AdminEmail,
        ["Seed:Admin:Password"] = AdminPassword,
    };

    [Fact]
    public async Task SeedAsync_creates_all_roles_and_the_admin()
    {
        using var provider = BuildServices(AdminSettings());

        await IdentitySeeder.SeedAsync(provider);

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            Assert.True(await roleManager.RoleExistsAsync(role), $"Role {role} was not created.");
        }

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var admin = await userManager.FindByEmailAsync(AdminEmail);
        Assert.NotNull(admin);
        Assert.True(await userManager.IsInRoleAsync(admin, AppRoles.Admin));
    }

    [Fact]
    public async Task SeedAsync_run_twice_does_not_create_a_second_admin()
    {
        using var provider = BuildServices(AdminSettings());

        await IdentitySeeder.SeedAsync(provider);
        await IdentitySeeder.SeedAsync(provider);

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        Assert.Single(await userManager.GetUsersInRoleAsync(AppRoles.Admin));
    }

    [Fact]
    public async Task SeedAsync_fails_when_no_admin_is_configured_or_exists()
    {
        using var provider = BuildServices(new Dictionary<string, string?>());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => IdentitySeeder.SeedAsync(provider));
        Assert.Contains("Seed:Admin", error.Message);
    }

    [Fact]
    public async Task SeedAsync_allows_missing_admin_settings_once_an_admin_exists()
    {
        using var provider = BuildServices(AdminSettings());
        await IdentitySeeder.SeedAsync(provider);

        // Same database, but the secrets are gone (for example, a later run).
        var configuration = (IConfigurationRoot)provider.GetRequiredService<IConfiguration>();
        configuration["Seed:Admin:Email"] = null;
        configuration["Seed:Admin:Password"] = null;

        await IdentitySeeder.SeedAsync(provider);
    }
}
