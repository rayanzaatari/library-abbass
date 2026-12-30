using LibrarySystem.Application.Loans;
using LibrarySystem.Web.Models.Shared;

namespace LibrarySystem.Web.Models.Loans;

public class MyLoansViewModel
{
    public IReadOnlyList<BorrowerLoanSummary> Current { get; init; } = [];
    public IReadOnlyList<BorrowerLoanSummary> Past { get; init; } = [];

    // Only the past loans have pages.
    public PagerViewModel Pager { get; init; } = new();
}
