using LibrarySystem.Application.Loans;
using LibrarySystem.Web.Models.Shared;

namespace LibrarySystem.Web.Models.Loans;

public class LoanListViewModel
{
    public bool OverdueOnly { get; init; }
    public IReadOnlyList<LoanSummary> Loans { get; init; } = [];
    public PagerViewModel Pager { get; init; } = new();
}
