using LibrarySystem.Application.Books;
using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Web.Models.Loans;
using LibrarySystem.Web.Models.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace LibrarySystem.Web.Controllers;

[Authorize(Roles = AppRoles.Staff)]
public class LoansController(
    ILoanService loanService,
    IBookService bookService,
    IStringLocalizer<SharedResource> localizer) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(bool overdueOnly = false, int page = 1)
    {
        var loans = await loanService.GetActiveAsync(overdueOnly, page);

        // Keep the overdue filter when the user goes to another page.
        var routeValues = new Dictionary<string, string>();
        if (overdueOnly) routeValues["overdueOnly"] = "true";

        return View(new LoanListViewModel
        {
            OverdueOnly = overdueOnly,
            Loans = loans.Items,
            Pager = PagerViewModel.From(loans, routeValues),
        });
    }

    [HttpGet]
    public Task<IActionResult> Create() => FormAsync(new LoanCreateViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LoanCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return await FormAsync(model);
        }

        try
        {
            var loan = await loanService.IssueAsync(model.BookId!.Value, model.BorrowerId!);
            TempData["Success"] = localizer["Loan_Issued", loan.DueAtUtc.ToLocalTime().ToString("d")].Value;
            return RedirectToAction(nameof(Create));
        }
        catch (DomainException ex)
        {
            AddError(ex);
            return await FormAsync(model);
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Return(int id, bool overdueOnly = false, int page = 1)
    {
        try
        {
            if (!await loanService.ReturnAsync(id)) return NotFound();
            TempData["Success"] = localizer["Loan_Returned"].Value;
        }
        catch (DomainException ex)
        {
            TempData["Error"] = localizer[ex.Code].Value;
        }

        return RedirectToAction(nameof(Index), new { overdueOnly, page });
    }

    private async Task<IActionResult> FormAsync(LoanCreateViewModel model)
    {
        var borrowers = await loanService.GetBorrowersAsync();
        var books = await bookService.GetAllAsync();

        model.Borrowers = borrowers
            .Select(b => new SelectListItem($"{b.FullName} ({b.Email})", b.Id))
            .ToList();
        model.Books = books
            .Select(b => new SelectListItem(
                localizer["Loan_BookOption", b.Title, b.AvailableCopies], b.Id.ToString()))
            .ToList();
        return View(model);
    }

    private void AddError(DomainException ex)
    {
        var field = ex.Code switch
        {
            "Loan_BorrowerNotFound" or "Loan_LimitReached" => nameof(LoanCreateViewModel.BorrowerId),
            "Loan_BookNotFound" or "Loan_NoCopies" or "Loan_AlreadyBorrowed" => nameof(LoanCreateViewModel.BookId),
            _ => string.Empty,
        };
        ModelState.AddModelError(field, localizer[ex.Code]);
    }
}
