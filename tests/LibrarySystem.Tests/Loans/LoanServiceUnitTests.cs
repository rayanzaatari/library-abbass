using LibrarySystem.Application.Loans;
using LibrarySystem.Application.Users;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Tests.Fakes;

namespace LibrarySystem.Tests.Loans;

// LoanServiceTests runs the same service on a SQLite database. These tests use
// fakes instead, so they check only the rules in LoanService.
public class LoanServiceUnitTests
{
    private const string BorrowerId = "borrower";
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 30, 0, TimeSpan.Zero);

    private readonly FakeLoanRepository _loans = new();
    private readonly FakeBookRepository _books = new();
    private readonly FakeUserRepository _users = new();
    private readonly FakeClock _clock = new(Now);
    private readonly LoanSettings _settings = new();
    private readonly LoanService _service;

    public LoanServiceUnitTests()
    {
        AddUser(BorrowerId, AppRoles.Borrower);
        for (var id = 1; id <= _settings.MaxActiveLoans + 1; id++) AddBook(id, copies: 2);
        _service = new LoanService(_loans, _books, _users, _clock, _settings);
    }

    [Fact]
    public async Task Issuing_a_loan_saves_it_with_the_due_date_and_takes_one_copy()
    {
        var loan = await _service.IssueAsync(1, BorrowerId);

        Assert.Same(loan, Assert.Single(_loans.Loans));
        Assert.Equal(1, loan.BookId);
        Assert.Equal(BorrowerId, loan.BorrowerId);
        Assert.Equal(Now.UtcDateTime, loan.BorrowedAtUtc);
        Assert.Equal(Now.UtcDateTime.AddDays(_settings.LoanDays), loan.DueAtUtc);
        Assert.Equal(1, _books.Books[1].AvailableCopies);
    }

    [Theory]
    [InlineData(AppRoles.Admin, true)]
    [InlineData(AppRoles.Librarian, true)]
    [InlineData(AppRoles.Borrower, false)]
    public async Task Staff_and_inactive_borrowers_cannot_borrow(string role, bool isActive)
    {
        AddUser("other", role, isActive);

        await AssertRefusedAsync("Loan_BorrowerNotFound", 1, "other");
    }

    [Fact]
    public async Task An_unknown_borrower_is_refused() =>
        await AssertRefusedAsync("Loan_BorrowerNotFound", 1, "missing");

    [Fact]
    public async Task An_unknown_book_is_refused() =>
        await AssertRefusedAsync("Loan_BookNotFound", 999, BorrowerId);

    [Fact]
    public async Task A_book_with_no_copies_left_is_refused()
    {
        AddBook(10, copies: 0);

        await AssertRefusedAsync("Loan_NoCopies", 10, BorrowerId);
    }

    [Fact]
    public async Task The_same_book_twice_is_refused_and_takes_no_copy()
    {
        await _service.IssueAsync(1, BorrowerId);

        await AssertRefusedAsync("Loan_AlreadyBorrowed", 1, BorrowerId);
        Assert.Equal(1, _books.Books[1].AvailableCopies);
    }

    [Fact]
    public async Task A_loan_over_the_limit_is_refused_and_takes_no_copy()
    {
        for (var id = 1; id <= _settings.MaxActiveLoans; id++) await _service.IssueAsync(id, BorrowerId);
        var nextId = _settings.MaxActiveLoans + 1;

        await AssertRefusedAsync("Loan_LimitReached", nextId, BorrowerId);
        Assert.Equal(2, _books.Books[nextId].AvailableCopies);
    }

    [Fact]
    public async Task Returning_one_loan_makes_room_for_another()
    {
        for (var id = 1; id <= _settings.MaxActiveLoans; id++) await _service.IssueAsync(id, BorrowerId);
        await _service.ReturnAsync(_loans.Loans[0].Id);

        await _service.IssueAsync(_settings.MaxActiveLoans + 1, BorrowerId);

        Assert.Equal(_settings.MaxActiveLoans, await _loans.CountActiveAsync(BorrowerId));
    }

    [Fact]
    public async Task Returning_a_loan_uses_the_clock_and_puts_the_copy_back()
    {
        var loan = await _service.IssueAsync(1, BorrowerId);
        _clock.Now = Now.AddDays(5);

        Assert.True(await _service.ReturnAsync(loan.Id));

        Assert.Equal(Now.UtcDateTime.AddDays(5), loan.ReturnedAtUtc);
        Assert.Equal(2, _books.Books[1].AvailableCopies);
        Assert.Equal(1, _loans.SavedReturns);
    }

    [Fact]
    public async Task Returning_twice_is_refused_and_saves_nothing_more()
    {
        var loan = await _service.IssueAsync(1, BorrowerId);
        await _service.ReturnAsync(loan.Id);

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.ReturnAsync(loan.Id));

        Assert.Equal("Loan_AlreadyReturned", error.Code);
        Assert.Equal(2, _books.Books[1].AvailableCopies);
        Assert.Equal(1, _loans.SavedReturns);
    }

    [Fact]
    public async Task Returning_an_unknown_loan_finds_nothing()
    {
        Assert.False(await _service.ReturnAsync(999));
        Assert.Equal(0, _loans.SavedReturns);
    }

    private void AddUser(string id, string role, bool isActive = true) =>
        _users.Users.Add(new UserSummary(id, id, $"{id}@example.com", role, isActive));

    private void AddBook(int id, int copies)
    {
        var book = new Book($"978000000000{id}", $"Book {id}", authorId: 1, categoryId: 1);
        if (copies > 0) book.AddCopies(copies);
        _books.Books[id] = book;
    }

    private async Task AssertRefusedAsync(string code, int bookId, string borrowerId)
    {
        var loansBefore = _loans.Loans.Count;

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.IssueAsync(bookId, borrowerId));

        Assert.Equal(code, error.Code);
        Assert.Equal(loansBefore, _loans.Loans.Count);
    }
}
