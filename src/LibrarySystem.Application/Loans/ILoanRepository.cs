using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public interface ILoanRepository
{
    Task<int> CountActiveAsync(string borrowerId);
    Task<bool> HasActiveAsync(string borrowerId, int bookId);
    Task<IReadOnlyList<LoanSummary>> GetActiveAsync(DateTime nowUtc, bool overdueOnly);
    Task<IReadOnlyList<BorrowerLoanSummary>> GetForBorrowerAsync(string borrowerId, DateTime nowUtc);
    Task<Loan?> GetByIdAsync(int id);
    Task AddAsync(Loan loan, Book book);
    Task SaveReturnAsync(Loan loan, Book book);
}
