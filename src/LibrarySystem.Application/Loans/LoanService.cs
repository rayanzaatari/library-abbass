using LibrarySystem.Application.Books;
using LibrarySystem.Application.Common;
using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Loans;

public class LoanService(
    ILoanRepository loans,
    IBookRepository books,
    IUserRepository users,
    TimeProvider clock,
    LoanSettings settings) : ILoanService
{
    public async Task<IReadOnlyList<UserSummary>> GetBorrowersAsync() =>
        (await users.GetAllAsync()).Where(CanBorrow).ToList();

    public Task<PagedResult<LoanSummary>> GetActiveAsync(bool overdueOnly, int page = 1) =>
        loans.GetActiveAsync(clock.GetUtcNow().UtcDateTime, overdueOnly, page, Paging.PageSize);

    public Task<IReadOnlyList<BorrowerLoanSummary>> GetCurrentForBorrowerAsync(string borrowerId) =>
        loans.GetCurrentForBorrowerAsync(borrowerId, clock.GetUtcNow().UtcDateTime);

    public Task<PagedResult<BorrowerLoanSummary>> GetPastForBorrowerAsync(string borrowerId, int page = 1) =>
        loans.GetPastForBorrowerAsync(borrowerId, page, Paging.PageSize);

    public async Task<Loan> IssueAsync(int bookId, string borrowerId)
    {
        var borrower = await users.GetAsync(borrowerId);
        if (borrower is null || !CanBorrow(borrower)) throw new DomainException("Loan_BorrowerNotFound");

        var book = await books.GetByIdAsync(bookId);
        if (book is null) throw new DomainException("Loan_BookNotFound");

        if (await loans.HasActiveAsync(borrowerId, bookId)) throw new DomainException("Loan_AlreadyBorrowed");
        if (await loans.CountActiveAsync(borrowerId) >= settings.MaxActiveLoans) throw new DomainException("Loan_LimitReached");

        book.CheckOut();
        var loan = new Loan(bookId, borrowerId, clock.GetUtcNow().UtcDateTime, settings.LoanDays);
        await loans.AddAsync(loan, book, settings.MaxActiveLoans);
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
