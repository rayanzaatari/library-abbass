using LibrarySystem.Application.Books;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Persistence;
using LibrarySystem.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Tests.Books;

public sealed class StockTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly LibraryDbContext _context;
    private readonly BookService _service;
    private readonly StepClock _clock = new();
    private readonly int _bookId;

    public StockTests()
    {
        _context = _database.CreateContext();
        var author = new Author("Robert C. Martin");
        var category = new Category("Programming");
        _context.AddRange(author, category);
        _context.SaveChanges();

        var book = new Book("9780132350884", "Clean Code", author.Id, category.Id);
        book.AddCopies(5);
        book.CheckOut();
        book.CheckOut();
        _context.Add(book);
        _context.SaveChanges();
        _bookId = book.Id;
        _context.ChangeTracker.Clear();

        _service = new BookService(
            new BookRepository(_context),
            new AuthorRepository(_context),
            new CategoryRepository(_context),
            _clock);
    }

    public void Dispose()
    {
        _context.Dispose();
        _database.Dispose();
    }

    [Fact]
    public async Task Adding_copies_raises_the_stock_and_saves_a_movement()
    {
        Assert.True(await _service.AddCopiesAsync(_bookId, 4, StockMovementReason.Donated));

        await AssertStockAsync(total: 9, available: 7);
        var movement = Assert.Single(await _service.GetMovementsAsync(_bookId));
        Assert.Equal(StockMovementType.Added, movement.Type);
        Assert.Equal(StockMovementReason.Donated, movement.Reason);
        Assert.Equal(4, movement.Quantity);
    }

    [Fact]
    public async Task Removing_copies_lowers_the_stock_and_saves_a_movement()
    {
        Assert.True(await _service.RemoveCopiesAsync(_bookId, 2, StockMovementReason.Damaged));

        await AssertStockAsync(total: 3, available: 1);
        var movement = Assert.Single(await _service.GetMovementsAsync(_bookId));
        Assert.Equal(StockMovementType.Removed, movement.Type);
        Assert.Equal(StockMovementReason.Damaged, movement.Reason);
        Assert.Equal(2, movement.Quantity);
    }

    [Fact]
    public async Task Every_available_copy_can_be_removed_but_the_loaned_ones_stay()
    {
        await _service.RemoveCopiesAsync(_bookId, 3, StockMovementReason.Lost);

        await AssertStockAsync(total: 2, available: 0);
    }

    [Fact]
    public async Task Removing_copies_that_are_on_loan_is_refused_and_saves_nothing()
    {
        var error = await Assert.ThrowsAsync<DomainException>(() =>
            _service.RemoveCopiesAsync(_bookId, 4, StockMovementReason.Lost));

        Assert.Equal("Stock_NotEnoughAvailable", error.Code);
        await AssertStockAsync(total: 5, available: 3);
        Assert.Empty(await _service.GetMovementsAsync(_bookId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task A_quantity_below_one_is_refused(int quantity)
    {
        var addError = await Assert.ThrowsAsync<DomainException>(() =>
            _service.AddCopiesAsync(_bookId, quantity, StockMovementReason.Purchased));
        var removeError = await Assert.ThrowsAsync<DomainException>(() =>
            _service.RemoveCopiesAsync(_bookId, quantity, StockMovementReason.Lost));

        Assert.Equal("Stock_QuantityMustBePositive", addError.Code);
        Assert.Equal("Stock_QuantityMustBePositive", removeError.Code);
    }

    [Fact]
    public async Task A_reason_that_does_not_fit_the_change_is_refused_and_saves_nothing()
    {
        var addError = await Assert.ThrowsAsync<DomainException>(() =>
            _service.AddCopiesAsync(_bookId, 1, StockMovementReason.Lost));
        var removeError = await Assert.ThrowsAsync<DomainException>(() =>
            _service.RemoveCopiesAsync(_bookId, 1, StockMovementReason.Purchased));

        Assert.Equal("Stock_ReasonInvalid", addError.Code);
        Assert.Equal("Stock_ReasonInvalid", removeError.Code);
        await AssertStockAsync(total: 5, available: 3);
        Assert.Empty(await _service.GetMovementsAsync(_bookId));
    }

    [Fact]
    public async Task History_shows_the_newest_movement_first()
    {
        await _service.AddCopiesAsync(_bookId, 1, StockMovementReason.Purchased);
        await _service.RemoveCopiesAsync(_bookId, 2, StockMovementReason.Lost);

        var movements = await _service.GetMovementsAsync(_bookId);

        Assert.Equal([2, 1], movements.Select(m => m.Quantity));
    }

    [Fact]
    public async Task A_missing_book_returns_false()
    {
        Assert.False(await _service.AddCopiesAsync(999, 1, StockMovementReason.Purchased));
        Assert.False(await _service.RemoveCopiesAsync(999, 1, StockMovementReason.Lost));
    }

    private async Task AssertStockAsync(int total, int available)
    {
        using var saved = _database.CreateContext();
        var book = await saved.Books.SingleAsync();
        Assert.Equal(total, book.TotalCopies);
        Assert.Equal(available, book.AvailableCopies);
    }

    private class StepClock : TimeProvider
    {
        private DateTimeOffset _now = new(2027, 1, 4, 9, 30, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => _now = _now.AddMinutes(1);
    }
}
