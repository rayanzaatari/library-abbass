using LibrarySystem.Application.Loans;

namespace LibrarySystem.Web.Models.Loans;

public class MyLoansViewModel
{
    public IReadOnlyList<BorrowerLoanSummary> Current { get; init; } = [];
    public IReadOnlyList<BorrowerLoanSummary> Past { get; init; } = [];

    public static MyLoansViewModel From(IReadOnlyList<BorrowerLoanSummary> loans) => new()
    {
        Current = loans.Where(l => l.ReturnedAtUtc is null).OrderBy(l => l.DueAtUtc).ToList(),
        Past = loans.Where(l => l.ReturnedAtUtc is not null).OrderByDescending(l => l.ReturnedAtUtc).ToList(),
    };
}
