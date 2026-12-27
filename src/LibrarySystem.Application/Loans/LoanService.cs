using LibrarySystem.Application.Books;
using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public class LoanService(
    ILoanRepository loans,
    IBookRepository books,
    IUserRepository users,
    TimeProvider clock) : ILoanService
{
    public const int MaxActiveLoans = 3;
    public const int LoanDays = 14;

    public async Task<IReadOnlyList<UserSummary>> GetBorrowersAsync() =>
        (await users.GetAllAsync()).Where(CanBorrow).ToList();

    public Task<IReadOnlyList<LoanSummary>> GetActiveAsync(bool overdueOnly) =>
        loans.GetActiveAsync(clock.GetUtcNow().UtcDateTime, overdueOnly);

    public Task<IReadOnlyList<BorrowerLoanSummary>> GetForBorrowerAsync(string borrowerId) =>
        loans.GetForBorrowerAsync(borrowerId, clock.GetUtcNow().UtcDateTime);

    public async Task<Loan> IssueAsync(int bookId, string borrowerId)
    {
        var borrower = await users.GetAsync(borrowerId);
        if (borrower is null || !CanBorrow(borrower)) throw new DomainException("Loan_BorrowerNotFound");

        var book = await books.GetByIdAsync(bookId);
        if (book is null) throw new DomainException("Loan_BookNotFound");

        if (await loans.HasActiveAsync(borrowerId, bookId)) throw new DomainException("Loan_AlreadyBorrowed");
        if (await loans.CountActiveAsync(borrowerId) >= MaxActiveLoans) throw new DomainException("Loan_LimitReached");

        book.CheckOut();
        var loan = new Loan(bookId, borrowerId, clock.GetUtcNow().UtcDateTime, LoanDays);
        await loans.AddAsync(loan, book);
        return loan;
    }

    public async Task<bool> ReturnAsync(int loanId)
    {
        var loan = await loans.GetByIdAsync(loanId);
        if (loan is null) return false;

        loan.Return(clock.GetUtcNow().UtcDateTime);
        loan.Book!.CheckIn();
        await loans.SaveReturnAsync(loan, loan.Book);
        return true;
    }

    private static bool CanBorrow(UserSummary user) => user.IsActive && user.Role == AppRoles.Borrower;
}
