using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Infrastructure.Identity;
using LibrarySystem.Infrastructure.Persistence;
using LibrarySystem.Infrastructure.Persistence.Repositories;
using LibrarySystem.Web;
using LibrarySystem.Web.Controllers;
using LibrarySystem.Web.Models.Account;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Tests.Users;

// Tests the user rules together with the real Identity services and a test database.
public sealed class UserManagementTests : IAsyncLifetime
{
    private const string Password = "Test#2026x";

    private readonly TestDatabase _database = new();
    private readonly ServiceProvider _services;
    private readonly IUserService _users;
    private readonly UserManager<ApplicationUser> _userManager;
    private string _adminId = "";
    private string _borrowerId = "";

    public UserManagementTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization(options => options.ResourcesPath = "Resources");
        services.AddHttpContextAccessor();
        services.AddControllersWithViews();
        services.AddSingleton(_ => _database.CreateContext());
        services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<LibraryDbContext>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserService, UserService>();

        _services = services.BuildServiceProvider();
        _users = _services.GetRequiredService<IUserService>();
        _userManager = _services.GetRequiredService<UserManager<ApplicationUser>>();
    }

    public async Task InitializeAsync()
    {
        var roles = _services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in AppRoles.All)
        {
            await roles.CreateAsync(new IdentityRole(role));
        }
        _adminId = await AddUserAsync("admin@test.local", AppRoles.Admin);
        _borrowerId = await AddUserAsync("borrower@test.local", AppRoles.Borrower);
    }

    public async Task DisposeAsync()
    {
        await _services.DisposeAsync();
        _database.Dispose();
    }

    [Fact]
    public async Task List_shows_every_user_with_their_role()
    {
        var users = await _users.GetAllAsync();

        Assert.Equal(2, users.Count);
        Assert.Equal(AppRoles.Admin, users.Single(u => u.Id == _adminId).Role);
        Assert.Equal(AppRoles.Borrower, users.Single(u => u.Id == _borrowerId).Role);
    }

    [Fact]
    public async Task New_librarian_gets_the_librarian_role_and_can_sign_in()
    {
        var errors = await _users.CreateLibrarianAsync("Lina", "lina@test.local", Password);

        Assert.Empty(errors);
        var lina = Assert.Single(await _users.GetAllAsync(), u => u.Email == "lina@test.local");
        Assert.Equal(AppRoles.Librarian, lina.Role);
        Assert.True(await CanSignInAsync("lina@test.local"));
    }

    [Fact]
    public async Task Weak_password_creates_no_account()
    {
        var errors = await _users.CreateLibrarianAsync("Lina", "lina@test.local", "password");

        Assert.NotEmpty(errors);
        Assert.Equal(2, (await _users.GetAllAsync()).Count);
    }

    [Fact]
    public async Task Email_can_be_used_only_once()
    {
        var error = await Assert.ThrowsAsync<DomainException>(
            () => _users.CreateLibrarianAsync("Copy", " BORROWER@test.local ", Password));

        Assert.Equal("User_EmailTaken", error.Code);
    }

    [Fact]
    public async Task Changing_the_role_replaces_the_old_one_and_the_old_cookie()
    {
        var oldStamp = await GetStampAsync(_borrowerId);

        Assert.True(await _users.ChangeRoleAsync(_borrowerId, AppRoles.Librarian, _adminId));

        var user = await _userManager.FindByIdAsync(_borrowerId);
        Assert.Equal([AppRoles.Librarian], await _userManager.GetRolesAsync(user!));
        Assert.NotEqual(oldStamp, await GetStampAsync(_borrowerId));
    }

    [Fact]
    public async Task Unknown_role_is_refused()
    {
        var error = await Assert.ThrowsAsync<DomainException>(
            () => _users.ChangeRoleAsync(_borrowerId, "Owner", _adminId));

        Assert.Equal("User_RoleInvalid", error.Code);
    }

    [Fact]
    public async Task Admin_cannot_demote_their_own_account()
    {
        var error = await Assert.ThrowsAsync<DomainException>(
            () => _users.ChangeRoleAsync(_adminId, AppRoles.Borrower, _adminId));

        Assert.Equal("User_CannotChangeOwnRole", error.Code);
        Assert.Equal(AppRoles.Admin, (await _users.GetAsync(_adminId))!.Role);
    }

    [Fact]
    public async Task Admin_cannot_deactivate_their_own_account()
    {
        var error = await Assert.ThrowsAsync<DomainException>(
            () => _users.DeactivateAsync(_adminId, _adminId));

        Assert.Equal("User_CannotDeactivateSelf", error.Code);
        Assert.True((await _users.GetAsync(_adminId))!.IsActive);
    }

    [Fact]
    public async Task Deactivated_user_cannot_sign_in_until_activated_again()
    {
        Assert.True(await CanSignInAsync("borrower@test.local"));
        var oldStamp = await GetStampAsync(_borrowerId);

        await _users.DeactivateAsync(_borrowerId, _adminId);
        Assert.False(await CanSignInAsync("borrower@test.local"));
        Assert.NotEqual(oldStamp, await GetStampAsync(_borrowerId));

        await _users.ActivateAsync(_borrowerId);
        Assert.True(await CanSignInAsync("borrower@test.local"));
    }

    [Fact]
    public async Task Changing_a_user_who_does_not_exist_returns_false()
    {
        Assert.False(await _users.ChangeRoleAsync("nobody", AppRoles.Borrower, _adminId));
        Assert.False(await _users.DeactivateAsync("nobody", _adminId));
        Assert.False(await _users.ActivateAsync("nobody"));
    }

    private async Task<string> AddUserAsync(string email, string role)
    {
        var user = new ApplicationUser { UserName = email, Email = email, FullName = role };
        Assert.True((await _userManager.CreateAsync(user, Password)).Succeeded);
        Assert.True((await _userManager.AddToRoleAsync(user, role)).Succeeded);
        return user.Id;
    }

    // Reads with a new context, to see what was really saved.
    private async Task<string?> GetStampAsync(string id)
    {
        await using var context = _database.CreateContext();
        return (await context.Users.FindAsync(id))!.SecurityStamp;
    }

    // Uses the real sign-in page: a redirect means signed in, a view means refused.
    private async Task<bool> CanSignInAsync(string email)
    {
        var httpContext = new DefaultHttpContext { RequestServices = _services };
        _services.GetRequiredService<IHttpContextAccessor>().HttpContext = httpContext;
        var controllerContext = new ControllerContext { HttpContext = httpContext };

        using var controller = new AccountController(
            _userManager,
            _services.GetRequiredService<SignInManager<ApplicationUser>>(),
            _services.GetRequiredService<IStringLocalizer<SharedResource>>())
        {
            ControllerContext = controllerContext,
            Url = new UrlHelper(new ActionContext(httpContext, new RouteData(), new())),
        };

        var result = await controller.Login(new LoginViewModel { Email = email, Password = Password });
        return result is RedirectToActionResult;
    }
}
