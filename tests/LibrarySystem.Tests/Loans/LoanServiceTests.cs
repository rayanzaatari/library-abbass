using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Identity;
using LibrarySystem.Infrastructure.Persistence;
using LibrarySystem.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LibrarySystem.Tests.Loans;

public sealed class LoanServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 30, 0, TimeSpan.Zero);

    private readonly TestDatabase _database = new();
    private readonly LibraryDbContext _context;
    private readonly LoanService _service;
    private readonly TestClock _clock = new();
    private readonly TestLogger _logger = new();
    private readonly string _borrowerId;
    private readonly string _otherBorrowerId;
    private readonly string _librarianId;
    private readonly string _inactiveId;
    private readonly int[] _bookIds;

    public LoanServiceTests()
    {
        _context = _database.CreateContext();
        var borrowerRole = new IdentityRole(AppRoles.Borrower);
        var librarianRole = new IdentityRole(AppRoles.Librarian);
        _context.AddRange(borrowerRole, librarianRole);

        _borrowerId = AddUser("Borrower One", borrowerRole);
        _otherBorrowerId = AddUser("Borrower Two", borrowerRole);
        _librarianId = AddUser("Librarian", librarianRole);
        _inactiveId = AddUser("Former Borrower", borrowerRole, isActive: false);

        var author = new Author("Robert C. Martin");
        var category = new Category("Programming");
        _context.AddRange(author, category);
        _context.SaveChanges();

        var books = Enumerable.Range(1, 4)
            .Select(i => new Book($"978000000000{i}", $"Book {i}", author.Id, category.Id))
            .ToList();
        foreach (var book in books) book.AddCopies(2);
        _context.AddRange(books);
        _context.SaveChanges();
        _bookIds = books.Select(b => b.Id).ToArray();
        _context.ChangeTracker.Clear();

        _service = CreateService(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
        _database.Dispose();
    }

    [Fact]
    public async Task Issuing_a_loan_saves_it_and_takes_one_copy()
    {
        await _service.IssueAsync(_bookIds[0], _borrowerId);

        using var saved = _database.CreateContext();
        var loan = await saved.Loans.SingleAsync();
        Assert.Equal(_borrowerId, loan.BorrowerId);
        Assert.Equal(_bookIds[0], loan.BookId);
        Assert.Equal(Now.UtcDateTime, loan.BorrowedAtUtc);
        Assert.Equal(Now.UtcDateTime.AddDays(14), loan.DueAtUtc);
        Assert.Null(loan.ReturnedAtUtc);
        await AssertStockAsync(_bookIds[0], total: 2, available: 1);
    }

    [Fact]
    public async Task A_book_with_no_copies_left_is_refused()
    {
        var thirdId = AddUser("Borrower Three", await _context.Roles.SingleAsync(r => r.Name == AppRoles.Borrower));
        await _context.SaveChangesAsync();
        await _service.IssueAsync(_bookIds[0], _borrowerId);
        await _service.IssueAsync(_bookIds[0], _otherBorrowerId);

        await AssertRefusedAsync("Loan_NoCopies", _bookIds[0], thirdId, loansBefore: 2);
        await AssertStockAsync(_bookIds[0], total: 2, available: 0);
    }

    [Fact]
    public async Task A_fourth_active_loan_is_refused()
    {
        foreach (var bookId in _bookIds.Take(3)) await _service.IssueAsync(bookId, _borrowerId);

        await AssertRefusedAsync("Loan_LimitReached", _bookIds[3], _borrowerId, loansBefore: 3);
        await AssertStockAsync(_bookIds[3], total: 2, available: 2);
    }

    [Fact]
    public async Task The_same_book_twice_is_refused()
    {
        await _service.IssueAsync(_bookIds[0], _borrowerId);

        await AssertRefusedAsync("Loan_AlreadyBorrowed", _bookIds[0], _borrowerId, loansBefore: 1);
        await AssertStockAsync(_bookIds[0], total: 2, available: 1);
    }

    [Fact]
    public async Task Returned_loans_do_not_count()
    {
        foreach (var bookId in _bookIds.Take(3)) await _service.IssueAsync(bookId, _borrowerId);
        var returned = await _context.Loans.SingleAsync(l => l.BookId == _bookIds[0]);
        await _service.ReturnAsync(returned.Id);

        await _service.IssueAsync(_bookIds[0], _borrowerId);

        await AssertStockAsync(_bookIds[0], total: 2, available: 1);
    }

    [Fact]
    public async Task Only_an_active_borrower_can_borrow()
    {
        await AssertRefusedAsync("Loan_BorrowerNotFound", _bookIds[0], _librarianId, loansBefore: 0);
        await AssertRefusedAsync("Loan_BorrowerNotFound", _bookIds[0], _inactiveId, loansBefore: 0);
        await AssertRefusedAsync("Loan_BorrowerNotFound", _bookIds[0], "missing", loansBefore: 0);
    }

    [Fact]
    public async Task A_book_changed_by_someone_else_meanwhile_is_refused()
    {
        var repository = new LoanRepository(_context, _logger);
        var book = await _context.Books.SingleAsync(b => b.Id == _bookIds[0]);
        using (var other = _database.CreateContext())
        {
            await other.Books.Where(b => b.Id == book.Id)
                .ExecuteUpdateAsync(set => set.SetProperty(b => b.RowVersion, new byte[] { 1 }));
        }

        book.CheckOut();
        var loan = new Loan(book.Id, _borrowerId, Now.UtcDateTime, loanDays: 14);
        var error = await Assert.ThrowsAsync<DomainException>(() => repository.AddAsync(loan, book, maxActiveLoans: 3));

        Assert.Equal("Loan_BookChanged", error.Code);
        using var saved = _database.CreateContext();
        Assert.Empty(await saved.Loans.ToListAsync());
        await AssertStockAsync(book.Id, total: 2, available: 2);
    }

    // The next two call the repository directly, like a request that passed the
    // checks in LoanService just before another request saved its loan.
    [Fact]
    public async Task The_same_book_is_refused_while_saving_too()
    {
        await _service.IssueAsync(_bookIds[0], _borrowerId);

        await AssertNotSavedAsync("Loan_AlreadyBorrowed", _bookIds[0], loansBefore: 1);
        await AssertStockAsync(_bookIds[0], total: 2, available: 1);
    }

    [Fact]
    public async Task A_loan_over_the_limit_is_refused_while_saving_too()
    {
        foreach (var bookId in _bookIds.Take(3)) await _service.IssueAsync(bookId, _borrowerId);

        await AssertNotSavedAsync("Loan_LimitReached", _bookIds[3], loansBefore: 3);
        await AssertStockAsync(_bookIds[3], total: 2, available: 2);
    }

    [Fact]
    public async Task The_database_refuses_a_second_open_loan_of_the_same_book()
    {
        await _service.IssueAsync(_bookIds[0], _borrowerId);

        _context.Loans.Add(new Loan(_bookIds[0], _borrowerId, Now.UtcDateTime, loanDays: 14));

        await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync());
    }

    [Fact]
    public async Task The_limit_and_the_loan_days_come_from_the_settings()
    {
        var service = CreateService(_context, new LoanSettings { MaxActiveLoans = 1, LoanDays = 7 });

        var loan = await service.IssueAsync(_bookIds[0], _borrowerId);
        var error = await Assert.ThrowsAsync<DomainException>(() => service.IssueAsync(_bookIds[1], _borrowerId));

        Assert.Equal(Now.UtcDateTime.AddDays(7), loan.DueAtUtc);
        Assert.Equal("Loan_LimitReached", error.Code);
    }

    [Fact]
    public async Task The_last_copy_cannot_be_lent_twice_at_the_same_moment()
    {
        var thirdId = AddUser("Borrower Three", await _context.Roles.SingleAsync(r => r.Name == AppRoles.Borrower));
        await _context.SaveChangesAsync();
        await _service.IssueAsync(_bookIds[0], _borrowerId);
        using var otherContext = _database.CreateContext();
        var staleBook = await otherContext.Books.SingleAsync(b => b.Id == _bookIds[0]);
        await _service.IssueAsync(_bookIds[0], _otherBorrowerId);
        await _context.Books.Where(b => b.Id == staleBook.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(b => b.RowVersion, new byte[] { 1 }));

        staleBook.CheckOut();
        var loan = new Loan(staleBook.Id, thirdId, Now.UtcDateTime, loanDays: 14);
        var error = await Assert.ThrowsAsync<DomainException>(
            () => new LoanRepository(otherContext, _logger).AddAsync(loan, staleBook, maxActiveLoans: 3));

        Assert.Equal("Loan_NoCopies", error.Code);
        Assert.Equal([LogLevel.Warning], _logger.Levels);
        Assert.Equal(2, await _context.Loans.CountAsync());
        await AssertStockAsync(_bookIds[0], total: 2, available: 0);
    }

    [Fact]
    public async Task A_missing_book_is_refused() =>
        await AssertRefusedAsync("Loan_BookNotFound", 999, _borrowerId, loansBefore: 0);

    [Fact]
    public async Task The_borrower_list_has_only_active_borrowers()
    {
        var borrowers = await _service.GetBorrowersAsync();

        Assert.Equal(["Borrower One", "Borrower Two"], borrowers.Select(b => b.FullName));
    }

    [Fact]
    public async Task Returning_a_loan_saves_the_date_and_puts_one_copy_back()
    {
        var loan = await _service.IssueAsync(_bookIds[0], _borrowerId);
        _clock.Current = Now.AddDays(5);

        Assert.True(await _service.ReturnAsync(loan.Id));

        using var saved = _database.CreateContext();
        Assert.Equal(Now.UtcDateTime.AddDays(5), (await saved.Loans.SingleAsync()).ReturnedAtUtc);
        await AssertStockAsync(_bookIds[0], total: 2, available: 2);
    }

    [Fact]
    public async Task Returning_twice_is_refused_and_stock_goes_back_only_once()
    {
        var loan = await _service.IssueAsync(_bookIds[0], _borrowerId);
        await _service.IssueAsync(_bookIds[0], _otherBorrowerId);
        await _service.ReturnAsync(loan.Id);
        _clock.Current = Now.AddDays(1);

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.ReturnAsync(loan.Id));

        Assert.Equal("Loan_AlreadyReturned", error.Code);
        using var saved = _database.CreateContext();
        Assert.Equal(Now.UtcDateTime, (await saved.Loans.SingleAsync(l => l.Id == loan.Id)).ReturnedAtUtc);
        await AssertStockAsync(_bookIds[0], total: 2, available: 1);
    }

    [Fact]
    public async Task Returning_a_missing_loan_finds_nothing() =>
        Assert.False(await _service.ReturnAsync(999));

    [Fact]
    public async Task A_return_is_refused_when_the_book_changes_at_the_same_moment()
    {
        var issued = await _service.IssueAsync(_bookIds[0], _borrowerId);
        var repository = new LoanRepository(_context, _logger);
        var loan = (await repository.GetByIdAsync(issued.Id))!;
        using (var other = _database.CreateContext())
        {
            await other.Books.Where(b => b.Id == loan.BookId)
                .ExecuteUpdateAsync(set => set.SetProperty(b => b.RowVersion, new byte[] { 1 }));
        }

        loan.Return(Now.UtcDateTime);
        loan.Book!.CheckIn();
        var error = await Assert.ThrowsAsync<DomainException>(() => repository.SaveReturnAsync(loan, loan.Book));

        Assert.Equal("Loan_ReturnNotSaved", error.Code);
        using var saved = _database.CreateContext();
        Assert.Null((await saved.Loans.SingleAsync()).ReturnedAtUtc);
        await AssertStockAsync(_bookIds[0], total: 2, available: 1);
    }

    [Fact]
    public async Task The_overdue_list_has_only_late_loans_that_are_not_returned()
    {
        await _service.IssueAsync(_bookIds[0], _borrowerId);
        var returnedLate = await _service.IssueAsync(_bookIds[1], _borrowerId);
        _clock.Current = Now.AddDays(10);
        await _service.IssueAsync(_bookIds[2], _otherBorrowerId);
        _clock.Current = Now.AddDays(15);
        await _service.ReturnAsync(returnedLate.Id);

        var overdue = Assert.Single((await _service.GetActiveAsync(overdueOnly: true)).Items);
        var active = (await _service.GetActiveAsync(overdueOnly: false)).Items;

        Assert.Equal("Book 1", overdue.BookTitle);
        Assert.Equal("Borrower One", overdue.BorrowerName);
        Assert.True(overdue.IsOverdue);
        Assert.Equal(["Book 1", "Book 3"], active.Select(l => l.BookTitle));
        Assert.Equal([true, false], active.Select(l => l.IsOverdue));
    }

    [Fact]
    public async Task A_loan_is_not_overdue_at_the_exact_due_time()
    {
        await _service.IssueAsync(_bookIds[0], _borrowerId);

        _clock.Current = Now.AddDays(14);
        Assert.Empty((await _service.GetActiveAsync(overdueOnly: true)).Items);

        _clock.Current = _clock.Current.AddSeconds(1);
        Assert.Single((await _service.GetActiveAsync(overdueOnly: true)).Items);
    }

    [Fact]
    public async Task A_borrower_gets_only_their_own_loans()
    {
        await _service.IssueAsync(_bookIds[0], _borrowerId);
        await _service.IssueAsync(_bookIds[1], _otherBorrowerId);

        var mine = Assert.Single(await _service.GetCurrentForBorrowerAsync(_borrowerId));
        var theirs = Assert.Single(await _service.GetCurrentForBorrowerAsync(_otherBorrowerId));

        Assert.Equal("Book 1", mine.BookTitle);
        Assert.Equal("Book 2", theirs.BookTitle);
        Assert.Empty(await _service.GetCurrentForBorrowerAsync("missing"));
    }

    [Fact]
    public async Task A_borrower_sees_returned_loans_and_only_open_ones_can_be_overdue()
    {
        var returnedLate = await _service.IssueAsync(_bookIds[0], _borrowerId);
        await _service.IssueAsync(_bookIds[1], _borrowerId);
        _clock.Current = Now.AddDays(15);
        await _service.ReturnAsync(returnedLate.Id);

        var past = Assert.Single((await _service.GetPastForBorrowerAsync(_borrowerId)).Items);
        var current = Assert.Single(await _service.GetCurrentForBorrowerAsync(_borrowerId));
        Assert.Equal("Book 1", past.BookTitle);
        Assert.False(past.IsOverdue);
        Assert.Equal("Book 2", current.BookTitle);
        Assert.True(current.IsOverdue);
        Assert.Empty((await _service.GetPastForBorrowerAsync(_otherBorrowerId)).Items);
    }

    [Fact]
    public async Task Current_loans_are_sorted_by_due_date_and_past_loans_by_latest_return()
    {
        var first = await _service.IssueAsync(_bookIds[0], _borrowerId);
        var second = await _service.IssueAsync(_bookIds[1], _borrowerId);
        _clock.Current = Now.AddDays(1);
        await _service.ReturnAsync(second.Id);
        await _service.IssueAsync(_bookIds[2], _borrowerId);
        _clock.Current = Now.AddDays(2);
        await _service.IssueAsync(_bookIds[3], _borrowerId);

        var current = await _service.GetCurrentForBorrowerAsync(_borrowerId);
        Assert.Equal(["Book 1", "Book 3", "Book 4"], current.Select(l => l.BookTitle));

        await _service.ReturnAsync(first.Id);
        var past = await _service.GetPastForBorrowerAsync(_borrowerId);
        Assert.Equal(["Book 1", "Book 2"], past.Items.Select(l => l.BookTitle));
    }

    private string AddUser(string fullName, IdentityRole role, bool isActive = true)
    {
        var user = new ApplicationUser { FullName = fullName, IsActive = isActive };
        _context.Add(user);
        _context.Add(new IdentityUserRole<string> { UserId = user.Id, RoleId = role.Id });
        return user.Id;
    }

    private LoanService CreateService(LibraryDbContext context, LoanSettings? settings = null) => new(
        new LoanRepository(context, _logger),
        new BookRepository(context),
        new UserRepository(context, userManager: null!),
        _clock,
        settings ?? new LoanSettings());

    private async Task AssertRefusedAsync(string code, int bookId, string borrowerId, int loansBefore)
    {
        var error = await Assert.ThrowsAsync<DomainException>(() => _service.IssueAsync(bookId, borrowerId));

        Assert.Equal(code, error.Code);
        using var saved = _database.CreateContext();
        Assert.Equal(loansBefore, await saved.Loans.CountAsync());
    }

    private async Task AssertNotSavedAsync(string code, int bookId, int loansBefore)
    {
        using var context = _database.CreateContext();
        var book = await context.Books.SingleAsync(b => b.Id == bookId);
        book.CheckOut();
        var loan = new Loan(bookId, _borrowerId, Now.UtcDateTime, loanDays: 14);

        var error = await Assert.ThrowsAsync<DomainException>(
            () => new LoanRepository(context, _logger).AddAsync(loan, book, maxActiveLoans: 3));

        Assert.Equal(code, error.Code);
        using var saved = _database.CreateContext();
        Assert.Equal(loansBefore, await saved.Loans.CountAsync());
    }

    private async Task AssertStockAsync(int bookId, int total, int available)
    {
        using var saved = _database.CreateContext();
        var book = await saved.Books.SingleAsync(b => b.Id == bookId);
        Assert.Equal(total, book.TotalCopies);
        Assert.Equal(available, book.AvailableCopies);
    }

    private class TestClock : TimeProvider
    {
        public DateTimeOffset Current { get; set; } = Now;

        public override DateTimeOffset GetUtcNow() => Current;
    }

    private class TestLogger : ILogger<LoanRepository>
    {
        public List<LogLevel> Levels { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter) => Levels.Add(logLevel);
    }
}
