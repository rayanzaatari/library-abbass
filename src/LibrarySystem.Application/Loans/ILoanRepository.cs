using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public interface ILoanRepository
{
    Task<int> CountActiveAsync(string borrowerId);
    Task<bool> HasActiveAsync(string borrowerId, int bookId);
    Task AddAsync(Loan loan, Book book);
}
