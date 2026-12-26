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

    public async Task AddAsync(Loan loan, Book book)
    {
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
    }
}
