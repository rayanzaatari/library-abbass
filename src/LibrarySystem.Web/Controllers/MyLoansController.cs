using System.Security.Claims;
using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Web.Models.Loans;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibrarySystem.Web.Controllers;

[Authorize(Roles = AppRoles.Borrower)]
public class MyLoansController(ILoanService loanService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var borrowerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (borrowerId is null) return Challenge();

        return View(MyLoansViewModel.From(await loanService.GetForBorrowerAsync(borrowerId)));
    }
}
