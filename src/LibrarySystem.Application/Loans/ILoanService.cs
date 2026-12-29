using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public interface ILoanService
{
    Task<IReadOnlyList<UserSummary>> GetBorrowersAsync();
    Task<IReadOnlyList<LoanSummary>> GetActiveAsync(bool overdueOnly);
    Task<IReadOnlyList<BorrowerLoanSummary>> GetForBorrowerAsync(string borrowerId);
    Task<Loan> IssueAsync(int bookId, string borrowerId);
    Task<bool> ReturnAsync(int loanId);
}
