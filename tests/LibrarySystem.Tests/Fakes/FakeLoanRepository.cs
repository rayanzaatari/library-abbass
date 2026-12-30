using LibrarySystem.Application.Common;
using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Tests.Fakes;

public class FakeLoanRepository : ILoanRepository
{
    public List<Loan> Loans { get; } = [];
    public int SavedReturns { get; private set; }

    public Task<int> CountActiveAsync(string borrowerId) =>
        Task.FromResult(Loans.Count(l => l.BorrowerId == borrowerId && l.ReturnedAtUtc is null));

    public Task<bool> HasActiveAsync(string borrowerId, int bookId) =>
        Task.FromResult(Loans.Any(l => l.BorrowerId == borrowerId && l.BookId == bookId && l.ReturnedAtUtc is null));

    public Task<Loan?> GetByIdAsync(int id) => Task.FromResult(Loans.SingleOrDefault(l => l.Id == id));

    public Task AddAsync(Loan loan, Book book, int maxActiveLoans)
    {
        // EF Core fills Id and Book in the real repository. Their setters are private, so the fake uses reflection.
        typeof(Loan).GetProperty(nameof(Loan.Id))!.SetValue(loan, Loans.Count + 1);
        typeof(Loan).GetProperty(nameof(Loan.Book))!.SetValue(loan, book);
        Loans.Add(loan);
        return Task.CompletedTask;
    }

    public Task SaveReturnAsync(Loan loan, Book book)
    {
        SavedReturns++;
        return Task.CompletedTask;
    }

    // These are database queries, so LoanServiceTests checks them with SQLite.
    public Task<PagedResult<LoanSummary>> GetActiveAsync(DateTime nowUtc, bool overdueOnly, int page, int pageSize) => throw new NotSupportedException();
    public Task<IReadOnlyList<BorrowerLoanSummary>> GetCurrentForBorrowerAsync(string borrowerId, DateTime nowUtc) => throw new NotSupportedException();
    public Task<PagedResult<BorrowerLoanSummary>> GetPastForBorrowerAsync(string borrowerId, int page, int pageSize) => throw new NotSupportedException();
}
