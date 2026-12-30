using System.Security.Claims;
using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Web.Models.Loans;
using LibrarySystem.Web.Models.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibrarySystem.Web.Controllers;

[Authorize(Roles = AppRoles.Borrower)]
public class MyLoansController(ILoanService loanService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        var borrowerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (borrowerId is null) return Challenge();

        var past = await loanService.GetPastForBorrowerAsync(borrowerId, page);

        return View(new MyLoansViewModel
        {
            Current = await loanService.GetCurrentForBorrowerAsync(borrowerId),
            Past = past.Items,
            Pager = PagerViewModel.From(past),
        });
    }
}
