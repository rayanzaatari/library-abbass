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
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException("Loan_BookChanged");
        }
        // The unique index on Loans refuses a second open loan of the same book.
        catch (DbUpdateException ex) when (ex.IsDuplicateKey())
        {
            throw new DomainException("Loan_AlreadyBorrowed");
        }

        await transaction.CommitAsync();
    }
}
