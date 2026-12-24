using System.Security.Claims;
using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Web.Models.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Web.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController(
    IUserService userService,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    // The Id of the signed-in Admin, read from their cookie. It never comes from the form.
    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var users = await userService.GetAllAsync();
        return View(users.Select(u => UserViewModel.From(u, CurrentUserId)).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View(new LibrarianCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LibrarianCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var errors = await userService.CreateLibrarianAsync(model.FullName, model.Email, model.Password);
            foreach (var error in errors)
            {
                ModelState.AddModelError(string.Empty, error);
            }
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(nameof(model.Email), localizer[ex.Code]);
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        TempData["Success"] = localizer["User_LibrarianCreated"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ChangeRole(string id)
    {
        var user = await userService.GetAsync(id);
        if (user is null) return NotFound();

        return RoleForm(new ChangeRoleViewModel { Role = user.Role }, user);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeRole(string id, ChangeRoleViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var user = await userService.GetAsync(id);
            if (user is null) return NotFound();

            return RoleForm(model, user);
        }

        return await ChangeAsync(() => userService.ChangeRoleAsync(id, model.Role, CurrentUserId), "User_RoleChanged");
    }

    // GET only shows the confirmation page. The POST below deactivates the user.
    [HttpGet]
    public async Task<IActionResult> Deactivate(string id)
    {
        var user = await userService.GetAsync(id);
        if (user is null) return NotFound();

        return View(UserViewModel.From(user, CurrentUserId));
    }

    [HttpPost]
    [ActionName("Deactivate")]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> DeactivateConfirmed(string id) =>
        ChangeAsync(() => userService.DeactivateAsync(id, CurrentUserId), "User_Deactivated");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Activate(string id) =>
        ChangeAsync(() => userService.ActivateAsync(id), "User_Activated");

    // Runs a change, then goes back to the list with a success or an error message.
    private async Task<IActionResult> ChangeAsync(Func<Task<bool>> change, string successKey)
    {
        try
        {
            var found = await change();
            if (!found) return NotFound();

            TempData["Success"] = localizer[successKey].Value;
        }
        catch (DomainException ex)
        {
            TempData["Error"] = localizer[ex.Code].Value;
        }
        return RedirectToAction(nameof(Index));
    }

    private ViewResult RoleForm(ChangeRoleViewModel model, UserSummary user)
    {
        model.FullName = user.FullName;
        model.Roles = AppRoles.All
            .Select(role => new SelectListItem(localizer[$"Role_{role}"], role))
            .ToList();
        return View(model);
    }
}
