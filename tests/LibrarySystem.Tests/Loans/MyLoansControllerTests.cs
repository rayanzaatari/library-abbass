using System.Security.Claims;
using LibrarySystem.Application.Common;
using LibrarySystem.Application.Loans;
using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Web.Controllers;
using LibrarySystem.Web.Models.Loans;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LibrarySystem.Tests.Loans;

public class MyLoansControllerTests
{
    private static readonly DateTime Day = new(2027, 1, 4, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task The_borrower_comes_from_the_sign_in_and_not_from_the_url()
    {
        var service = new FakeLoanService();
        var controller = CreateController(service, new Claim(ClaimTypes.NameIdentifier, "me"));
        controller.Request.QueryString = new QueryString("?borrowerId=other&id=other");

        await controller.Index();

        Assert.Equal(["me", "me"], service.RequestedIds);
        var parameters = typeof(MyLoansController).GetMethod(nameof(MyLoansController.Index))!.GetParameters();
        Assert.Equal(["page"], parameters.Select(p => p.Name));
    }

    [Fact]
    public async Task Without_a_user_id_nothing_is_loaded()
    {
        var service = new FakeLoanService();

        Assert.IsType<ChallengeResult>(await CreateController(service).Index());
        Assert.Empty(service.RequestedIds);
    }

    [Fact]
    public void Only_borrowers_can_open_the_page()
    {
        var authorize = (AuthorizeAttribute)Attribute.GetCustomAttribute(
            typeof(MyLoansController), typeof(AuthorizeAttribute))!;

        Assert.Equal(AppRoles.Borrower, authorize.Roles);
    }

    [Fact]
    public async Task The_page_shows_current_and_past_loans_and_passes_the_page_number_on()
    {
        var service = new FakeLoanService(Loan(1, due: 9), Loan(3, due: 5, returned: 2));
        var controller = CreateController(service, new Claim(ClaimTypes.NameIdentifier, "me"));

        var view = Assert.IsType<ViewResult>(await controller.Index(page: 2));
        var model = Assert.IsType<MyLoansViewModel>(view.Model);

        Assert.Equal(1, Assert.Single(model.Current).Id);
        Assert.Equal(3, Assert.Single(model.Past).Id);
        Assert.Equal(2, model.Pager.Page);
    }

    private static BorrowerLoanSummary Loan(int id, int due, int? returned = null) =>
        new(id, id, $"Book {id}", Day, Day.AddDays(due),
            returned is null ? null : Day.AddDays(returned.Value), IsOverdue: false);

    private static MyLoansController CreateController(ILoanService service, params Claim[] claims) => new(service)
    {
        ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")) },
        },
    };

    private class FakeLoanService(params BorrowerLoanSummary[] loans) : ILoanService
    {
        public List<string> RequestedIds { get; } = [];

        public Task<IReadOnlyList<BorrowerLoanSummary>> GetCurrentForBorrowerAsync(string borrowerId)
        {
            RequestedIds.Add(borrowerId);
            return Task.FromResult<IReadOnlyList<BorrowerLoanSummary>>(loans.Where(l => l.ReturnedAtUtc is null).ToList());
        }

        public Task<PagedResult<BorrowerLoanSummary>> GetPastForBorrowerAsync(string borrowerId, int page = 1)
        {
            RequestedIds.Add(borrowerId);
            var past = loans.Where(l => l.ReturnedAtUtc is not null).ToList();
            return Task.FromResult(new PagedResult<BorrowerLoanSummary>(past, page, Paging.PageSize, 15));
        }

        public Task<IReadOnlyList<UserSummary>> GetBorrowersAsync() => throw new NotSupportedException();
        public Task<PagedResult<LoanSummary>> GetActiveAsync(bool overdueOnly, int page = 1) => throw new NotSupportedException();
        public Task<Loan> IssueAsync(int bookId, string borrowerId) => throw new NotSupportedException();
        public Task<bool> ReturnAsync(int loanId) => throw new NotSupportedException();
    }
}
