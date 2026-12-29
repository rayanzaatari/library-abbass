using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public interface ILoanRepository
{
    Task<int> CountActiveAsync(string borrowerId);
    Task<bool> HasActiveAsync(string borrowerId, int bookId);
    // Checks the duplicate and the limit again while saving, because two requests
    // for the same borrower can pass the checks in LoanService at the same moment.
    Task AddAsync(Loan loan, Book book, int maxActiveLoans);
}
