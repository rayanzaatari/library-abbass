using LibrarySystem.Application.Loans;

namespace LibrarySystem.Web.Models.Loans;

public class LoanListViewModel
{
    public bool OverdueOnly { get; init; }
    public IReadOnlyList<LoanSummary> Loans { get; init; } = [];
}
