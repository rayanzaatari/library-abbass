using LibrarySystem.Application.Loans;
using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Tests.Fakes;

namespace LibrarySystem.Tests.Loans;

// LoanServiceTests checks the lending rules with a real database. The fakes here
// also count the saves, so these tests can check that a refusal never tries to save.
public class LoanServiceUnitTests
{
    private const string BorrowerId = "borrower";
    private const int BookId = 1;
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 30, 0, TimeSpan.Zero);

    private readonly FakeLoanRepository _loans = new();
    private readonly FakeBookRepository _books = new();
    private readonly FakeUserRepository _users = new();
    private readonly LoanService _service;

    public LoanServiceUnitTests()
    {
        AddUser(BorrowerId, AppRoles.Borrower);
        var book = new Book("9780132350884", "Clean Code", authorId: 1, categoryId: 1);
        book.AddCopies(2);
        _books.Books[BookId] = book;
        _service = new LoanService(_loans, _books, _users, new FakeClock(Now), new LoanSettings());
    }

    [Fact]
    public async Task An_admin_cannot_borrow_and_nothing_is_saved()
    {
        AddUser("admin", AppRoles.Admin);

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.IssueAsync(BookId, "admin"));

        Assert.Equal("Loan_BorrowerNotFound", error.Code);
        Assert.Empty(_loans.Loans);
        Assert.Equal(2, _books.Books[BookId].AvailableCopies);
    }

    [Fact]
    public async Task Returning_twice_is_refused_and_saves_nothing_more()
    {
        var loan = await _service.IssueAsync(BookId, BorrowerId);
        await _service.ReturnAsync(loan.Id);

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.ReturnAsync(loan.Id));

        Assert.Equal("Loan_AlreadyReturned", error.Code);
        Assert.Equal(2, _books.Books[BookId].AvailableCopies);
        Assert.Equal(1, _loans.SavedReturns);
    }

    [Fact]
    public async Task Returning_an_unknown_loan_finds_nothing()
    {
        Assert.False(await _service.ReturnAsync(999));
        Assert.Equal(0, _loans.SavedReturns);
    }

    private void AddUser(string id, string role) =>
        _users.Users.Add(new UserSummary(id, id, $"{id}@example.com", role, IsActive: true));
}
