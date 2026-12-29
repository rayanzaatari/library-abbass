using LibrarySystem.Application.Books;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Web.Models.Stock;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Web.Controllers;

[Authorize(Roles = AppRoles.Staff)]
public class StockController(
    IBookService bookService,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet]
    public Task<IActionResult> Add(int id) =>
        FormAsync(id, new StockChangeViewModel(), StockMovement.AddReasons);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Add(int id, StockChangeViewModel model) =>
        ChangeAsync(id, model, bookService.AddCopiesAsync, StockMovement.AddReasons, "Stock_Added");

    [HttpGet]
    public Task<IActionResult> Remove(int id) =>
        FormAsync(id, new StockChangeViewModel(), StockMovement.RemoveReasons);

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> Remove(int id, StockChangeViewModel model) =>
        ChangeAsync(id, model, bookService.RemoveCopiesAsync, StockMovement.RemoveReasons, "Stock_Removed");

    private async Task<IActionResult> ChangeAsync(
        int id,
        StockChangeViewModel model,
        Func<int, int, StockMovementReason, Task<bool>> change,
        IReadOnlyList<StockMovementReason> reasons,
        string successKey)
    {
        if (!ModelState.IsValid)
        {
            return await FormAsync(id, model, reasons);
        }

        bool found;
        try
        {
            found = await change(id, model.Quantity!.Value, model.Reason!.Value);
        }
        catch (DomainException ex)
        {
            AddError(ex);
            return await FormAsync(id, model, reasons);
        }
        if (!found) return NotFound();

        TempData["Success"] = localizer[successKey].Value;
        return RedirectToAction("Details", "Books", new { id });
    }

    private async Task<IActionResult> FormAsync(
        int id, StockChangeViewModel model, IReadOnlyList<StockMovementReason> reasons)
    {
        var book = await bookService.GetAsync(id);
        if (book is null) return NotFound();

        model.BookTitle = book.Title;
        model.AvailableCopies = book.AvailableCopies;
        model.TotalCopies = book.TotalCopies;
        model.Reasons = reasons
            .Select(r => new SelectListItem(localizer[$"StockReason_{r}"], r.ToString()))
            .ToList();
        return View(model);
    }

    private void AddError(DomainException ex)
    {
        var field = ex.Code switch
        {
            "Stock_NotEnoughAvailable" or "Stock_QuantityMustBePositive" => nameof(StockChangeViewModel.Quantity),
            "Stock_ReasonInvalid" => nameof(StockChangeViewModel.Reason),
            _ => string.Empty,
        };
        ModelState.AddModelError(field, localizer[ex.Code]);
    }
}
