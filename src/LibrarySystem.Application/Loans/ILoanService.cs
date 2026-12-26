using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public interface ILoanService
{
    Task<IReadOnlyList<UserSummary>> GetBorrowersAsync();
    Task<Loan> IssueAsync(int bookId, string borrowerId);
}
