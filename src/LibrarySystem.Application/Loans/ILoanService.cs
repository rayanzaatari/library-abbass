using LibrarySystem.Application.Common;
using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public interface ILoanService
{
    Task<IReadOnlyList<UserSummary>> GetBorrowersAsync();
    Task<PagedResult<LoanSummary>> GetActiveAsync(bool overdueOnly, int page = 1);
    // Current loans need no pages: a borrower can only have a few (LoanSettings.MaxActiveLoans).
    Task<IReadOnlyList<BorrowerLoanSummary>> GetCurrentForBorrowerAsync(string borrowerId);
    Task<PagedResult<BorrowerLoanSummary>> GetPastForBorrowerAsync(string borrowerId, int page = 1);
    Task<Loan> IssueAsync(int bookId, string borrowerId);
    Task<bool> ReturnAsync(int loanId);
}
