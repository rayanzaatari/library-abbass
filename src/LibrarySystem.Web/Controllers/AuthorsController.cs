using LibrarySystem.Application.Authors;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Web.Models.Authors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Web.Controllers;

[Authorize(Roles = AppRoles.Staff)]
public class AuthorsController(
    IAuthorService authorService,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var authors = await authorService.GetAllAsync();
        return View(authors.Select(AuthorViewModel.From).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View(new AuthorFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AuthorFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await authorService.CreateAsync(model.Name);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(nameof(model.Name), localizer[ex.Code]);
            return View(model);
        }

        TempData["Success"] = localizer["Author_Created"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var author = await authorService.GetAsync(id);
        if (author is null) return NotFound();

        return View(new AuthorFormViewModel { Name = author.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AuthorFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool found;
        try
        {
            found = await authorService.RenameAsync(id, model.Name);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(nameof(model.Name), localizer[ex.Code]);
            return View(model);
        }
        if (!found) return NotFound();

        TempData["Success"] = localizer["Author_Updated"].Value;
        return RedirectToAction(nameof(Index));
    }

    // GET only shows the confirmation page. The POST below does the delete.
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var author = await authorService.GetAsync(id);
        if (author is null) return NotFound();

        return View(AuthorViewModel.From(author));
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            var found = await authorService.DeleteAsync(id);
            if (!found) return NotFound();
        }
        catch (DomainException ex)
        {
            TempData["Error"] = localizer[ex.Code].Value;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = localizer["Author_Deleted"].Value;
        return RedirectToAction(nameof(Index));
    }
}
