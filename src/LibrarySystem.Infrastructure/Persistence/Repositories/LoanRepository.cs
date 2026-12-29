using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Infrastructure.Persistence.Repositories;

public class LoanRepository(LibraryDbContext context) : ILoanRepository
{
    public Task<int> CountActiveAsync(string borrowerId) =>
        context.Loans.CountAsync(l => l.BorrowerId == borrowerId && l.ReturnedAtUtc == null);

    public Task<bool> HasActiveAsync(string borrowerId, int bookId) =>
        context.Loans.AnyAsync(l =>
            l.BorrowerId == borrowerId && l.BookId == bookId && l.ReturnedAtUtc == null);

    public async Task<IReadOnlyList<LoanSummary>> GetActiveAsync(DateTime nowUtc, bool overdueOnly)
    {
        var active = context.Loans.Where(l => l.ReturnedAtUtc == null);
        if (overdueOnly) active = active.Where(l => l.DueAtUtc < nowUtc);

        return await active
            .OrderBy(l => l.DueAtUtc).ThenBy(l => l.Id)
            .Join(context.Users, l => l.BorrowerId, u => u.Id, (l, u) => new LoanSummary(
                l.Id, l.Book!.Title,
                u.FullName, u.Email ?? "",
                l.BorrowedAtUtc, l.DueAtUtc,
                l.DueAtUtc < nowUtc))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<BorrowerLoanSummary>> GetForBorrowerAsync(string borrowerId, DateTime nowUtc) =>
        await context.Loans
            .Where(l => l.BorrowerId == borrowerId)
            .OrderByDescending(l => l.BorrowedAtUtc).ThenByDescending(l => l.Id)
            .Select(l => new BorrowerLoanSummary(
                l.Id, l.BookId, l.Book!.Title,
                l.BorrowedAtUtc, l.DueAtUtc, l.ReturnedAtUtc,
                l.ReturnedAtUtc == null && l.DueAtUtc < nowUtc))
            .ToListAsync();

    public Task<Loan?> GetByIdAsync(int id) =>
        context.Loans.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == id);

    public async Task AddAsync(Loan loan, Book book, int maxActiveLoans)
    {
        await using var transaction = await context.Database.BeginTransactionAsync();

        // This update changes no value. It locks the borrower's row until the transaction
        // ends, so a second loan for the same borrower waits here and then sees the first.
        await context.Users.Where(u => u.Id == loan.BorrowerId)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.IsActive, u => u.IsActive));

        if (await HasActiveAsync(loan.BorrowerId, loan.BookId)) throw new DomainException("Loan_AlreadyBorrowed");
        if (await CountActiveAsync(loan.BorrowerId) >= maxActiveLoans) throw new DomainException("Loan_LimitReached");

        context.Books.Update(book);
        context.Loans.Add(loan);
        await SaveAsync("Loan_BookChanged");
        await transaction.CommitAsync();
    }

    public async Task SaveReturnAsync(Loan loan, Book book)
    {
        context.Books.Update(book);
        context.Loans.Update(loan);
        await SaveAsync("Loan_ReturnNotSaved");
    }

    private async Task SaveAsync(string conflictCode)
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException(conflictCode);
        }
        // The unique index on Loans refuses a second open loan of the same book.
        catch (DbUpdateException ex) when (ex.IsDuplicateKey())
        {
            throw new DomainException("Loan_AlreadyBorrowed");
        }
    }
}
