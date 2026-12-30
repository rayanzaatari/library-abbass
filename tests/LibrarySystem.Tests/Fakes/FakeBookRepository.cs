using LibrarySystem.Application.Books;
using LibrarySystem.Application.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Tests.Fakes;

public class FakeBookRepository : IBookRepository
{
    public Dictionary<int, Book> Books { get; } = [];

    public Task<Book?> GetByIdAsync(int id) => Task.FromResult(Books.GetValueOrDefault(id));

    // LoanService doesn't use these. If that changes, the test fails with a clear error.
    public Task<PagedResult<BookSummary>> SearchAsync(string? search, int? categoryId, int page, int pageSize) => throw new NotSupportedException();
    public Task<IReadOnlyList<BookSummary>> GetAllAsync() => throw new NotSupportedException();
    public Task<BookSummary?> GetSummaryAsync(int id) => throw new NotSupportedException();
    public Task<bool> IsbnExistsAsync(string isbn, int? exceptId = null) => throw new NotSupportedException();
    public Task AddAsync(Book book, DateTime nowUtc) => throw new NotSupportedException();
    public Task UpdateAsync(Book book, byte[] rowVersion) => throw new NotSupportedException();
    public Task SaveStockChangeAsync(Book book, StockMovement movement) => throw new NotSupportedException();
    public Task<IReadOnlyList<StockMovementSummary>> GetMovementsAsync(int bookId) => throw new NotSupportedException();
}
