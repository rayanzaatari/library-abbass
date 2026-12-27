using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LibrarySystem.Infrastructure.Persistence.Repositories;

public class LoanRepository(LibraryDbContext context, ILogger<LoanRepository> logger) : ILoanRepository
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

    public async Task AddAsync(Loan loan, Book book)
    {
        context.Books.Update(book);
        context.Loans.Add(loan);
        if (await TrySaveAsync(book.Id)) return;

        var hasCopies = await context.Books.AnyAsync(b => b.Id == book.Id && b.AvailableCopies > 0);
        throw new DomainException(hasCopies ? "Loan_BookChanged" : "Loan_NoCopies");
    }

    public async Task SaveReturnAsync(Loan loan, Book book)
    {
        context.Books.Update(book);
        context.Loans.Update(loan);
        if (!await TrySaveAsync(book.Id)) throw new DomainException("Loan_ReturnNotSaved");
    }

    private async Task<bool> TrySaveAsync(int bookId)
    {
        try
        {
            await context.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            logger.LogWarning(ex, "Book {BookId} was changed by another request, so nothing was saved.", bookId);
            return false;
        }
    }
}
