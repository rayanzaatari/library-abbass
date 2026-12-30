using LibrarySystem.Application.Books;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Persistence;
using LibrarySystem.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Tests.Books;

// Tests the book rules together with the real repository and a test database.
public sealed class BookServiceTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 30, 0, TimeSpan.Zero);

    private readonly TestDatabase _database = new();
    private readonly LibraryDbContext _context;
    private readonly BookService _service;
    private readonly Author _martin = new("Robert C. Martin");
    private readonly Author _rowling = new("J.K. Rowling");
    private readonly Category _programming = new("Programming");
    private readonly Category _fantasy = new("Fantasy");

    public BookServiceTests()
    {
        _context = _database.CreateContext();
        _context.AddRange(_martin, _rowling, _programming, _fantasy);
        _context.SaveChanges();

        _service = new BookService(
            new BookRepository(_context),
            new AuthorRepository(_context),
            new CategoryRepository(_context),
            new FixedClock());
    }

    public void Dispose()
    {
        _context.Dispose();
        _database.Dispose();
    }

    [Theory]
    [InlineData("Clean", "Clean Code")]                  // title
    [InlineData("Rowling", "Harry Potter")]              // author
    [InlineData("0132350", "Clean Code")]                // part of the ISBN
    [InlineData("978-0-13-235088-4", "Clean Code")]      // ISBN with hyphens
    [InlineData("  Potter  ", "Harry Potter")]           // spaces around the text
    public async Task Search_finds_a_book_by_title_author_or_isbn(string search, string expectedTitle)
    {
        await AddTwoBooksAsync();

        var books = (await _service.SearchAsync(search, categoryId: null)).Items;

        Assert.Equal(expectedTitle, Assert.Single(books).Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Search_without_text_returns_every_book_sorted_by_title(string? search)
    {
        await AddTwoBooksAsync();

        var books = (await _service.SearchAsync(search, categoryId: null)).Items;

        Assert.Equal(["Clean Code", "Harry Potter"], books.Select(b => b.Title));
    }

    [Theory]
    [InlineData("no such book")]
    [InlineData("-")]   // an empty ISBN once the hyphen is removed; it must not match everything
    public async Task Search_without_a_match_returns_nothing(string search)
    {
        await AddTwoBooksAsync();

        Assert.Empty((await _service.SearchAsync(search, categoryId: null)).Items);
    }

    [Fact]
    public async Task Search_filters_by_category_and_combines_it_with_the_text()
    {
        await AddTwoBooksAsync();

        var fantasy = (await _service.SearchAsync(null, _fantasy.Id)).Items;
        var cleanInFantasy = (await _service.SearchAsync("Clean", _fantasy.Id)).Items;

        Assert.Equal("Harry Potter", Assert.Single(fantasy).Title);
        Assert.Empty(cleanInFantasy);
    }

    [Fact]
    public async Task Create_saves_the_opening_stock_as_the_first_movement()
    {
        await _service.CreateAsync("9780132350884", "Clean Code", _martin.Id, _programming.Id, openingStock: 5);

        using var saved = _database.CreateContext();
        var book = await saved.Books.SingleAsync();
        var movement = await saved.StockMovements.SingleAsync();
        Assert.Equal(5, book.TotalCopies);
        Assert.Equal(5, book.AvailableCopies);
        Assert.Equal(book.Id, movement.BookId);
        Assert.Equal(StockMovementType.Added, movement.Type);
        Assert.Equal(StockMovementReason.OpeningStock, movement.Reason);
        Assert.Equal(5, movement.Quantity);
        Assert.Equal(Now.UtcDateTime, movement.CreatedAtUtc);
    }

    [Fact]
    public async Task Create_with_no_opening_stock_saves_no_movement()
    {
        await _service.CreateAsync("9780132350884", "Clean Code", _martin.Id, _programming.Id, openingStock: 0);

        using var saved = _database.CreateContext();
        Assert.Equal(0, (await saved.Books.SingleAsync()).TotalCopies);
        Assert.Empty(await saved.StockMovements.ToListAsync());
    }

    [Fact]
    public async Task Create_refuses_an_isbn_that_is_already_used()
    {
        await _service.CreateAsync("978-0-13-235088-4", "Clean Code", _martin.Id, _programming.Id, 1);

        var error = await Assert.ThrowsAsync<DomainException>(() =>
            _service.CreateAsync("9780132350884", "Copy", _martin.Id, _programming.Id, 1));

        Assert.Equal("Book_IsbnTaken", error.Code);
    }

    [Fact]
    public async Task Update_saves_when_the_book_has_not_changed()
    {
        var book = await AddCleanCodeAsync();

        await _service.UpdateAsync(
            book.Id, book.Isbn, "Clean Code 2", book.AuthorId, book.CategoryId, book.RowVersion);

        using var saved = _database.CreateContext();
        Assert.Equal("Clean Code 2", (await saved.Books.SingleAsync()).Title);
    }

    [Fact]
    public async Task Update_with_an_old_version_is_refused_and_saves_nothing()
    {
        var book = await AddCleanCodeAsync();
        byte[] oldVersion = [1, 2, 3];

        var error = await Assert.ThrowsAsync<DomainException>(() => _service.UpdateAsync(
            book.Id, book.Isbn, "Clean Code 2", book.AuthorId, book.CategoryId, oldVersion));

        Assert.Equal("Book_ChangedByOther", error.Code);
        using var saved = _database.CreateContext();
        Assert.Equal("Clean Code", (await saved.Books.SingleAsync()).Title);
    }

    private async Task AddTwoBooksAsync()
    {
        await _service.CreateAsync("9780747532699", "Harry Potter", _rowling.Id, _fantasy.Id, 2);
        await _service.CreateAsync("978-0-13-235088-4", "Clean Code", _martin.Id, _programming.Id, 5);
    }

    private async Task<BookSummary> AddCleanCodeAsync()
    {
        await _service.CreateAsync("9780132350884", "Clean Code", _martin.Id, _programming.Id, 1);
        return Assert.Single((await _service.SearchAsync(null, null)).Items);
    }

    // Always gives the same time, so a test can check the exact value that was saved.
    private class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
