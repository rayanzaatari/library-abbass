using LibrarySystem.Application.Categories;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Web.Models.Categories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Web.Controllers;

[Authorize(Roles = AppRoles.Staff)]
public class CategoriesController(
    ICategoryService categoryService,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = await categoryService.GetAllAsync();
        return View(categories.Select(CategoryViewModel.From).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View(new CategoryFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            await categoryService.CreateAsync(model.Name);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(nameof(model.Name), localizer[ex.Code]);
            return View(model);
        }

        TempData["Success"] = localizer["Category_Created"].Value;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await categoryService.GetAsync(id);
        if (category is null) return NotFound();

        return View(new CategoryFormViewModel { Name = category.Name });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        bool found;
        try
        {
            found = await categoryService.RenameAsync(id, model.Name);
        }
        catch (DomainException ex)
        {
            ModelState.AddModelError(nameof(model.Name), localizer[ex.Code]);
            return View(model);
        }
        if (!found) return NotFound();

        TempData["Success"] = localizer["Category_Updated"].Value;
        return RedirectToAction(nameof(Index));
    }

    // GET only shows the confirmation page. The POST below does the delete.
    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await categoryService.GetAsync(id);
        if (category is null) return NotFound();

        return View(CategoryViewModel.From(category));
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        try
        {
            var found = await categoryService.DeleteAsync(id);
            if (!found) return NotFound();
        }
        catch (DomainException ex)
        {
            TempData["Error"] = localizer[ex.Code].Value;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = localizer["Category_Deleted"].Value;
        return RedirectToAction(nameof(Index));
    }
}
