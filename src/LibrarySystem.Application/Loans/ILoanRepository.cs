using LibrarySystem.Application.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public interface ILoanRepository
{
    Task<int> CountActiveAsync(string borrowerId);
    Task<bool> HasActiveAsync(string borrowerId, int bookId);
    Task<PagedResult<LoanSummary>> GetActiveAsync(DateTime nowUtc, bool overdueOnly, int page, int pageSize);
    Task<IReadOnlyList<BorrowerLoanSummary>> GetCurrentForBorrowerAsync(string borrowerId, DateTime nowUtc);
    Task<PagedResult<BorrowerLoanSummary>> GetPastForBorrowerAsync(string borrowerId, int page, int pageSize);
    Task<Loan?> GetByIdAsync(int id);
    // Checks the duplicate and the limit again while saving, because two requests
    // for the same borrower can pass the checks in LoanService at the same moment.
    Task AddAsync(Loan loan, Book book, int maxActiveLoans);
    Task SaveReturnAsync(Loan loan, Book book);
}
