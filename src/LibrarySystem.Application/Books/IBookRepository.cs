using LibrarySystem.Application.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Books;

// What the application needs from the database. The EF Core code that does it
// is in Infrastructure, so this layer doesn't know which database is used.
public interface IBookRepository
{
    // A null search or categoryId means "don't filter by this".
    Task<PagedResult<BookSummary>> SearchAsync(string? search, int? categoryId, int page, int pageSize);
    // Every book, for the dropdown on the loan form.
    Task<IReadOnlyList<BookSummary>> GetAllAsync();
    Task<BookSummary?> GetSummaryAsync(int id);
    Task<Book?> GetByIdAsync(int id);
    // exceptId skips the book being edited, so it doesn't clash with itself.
    Task<bool> IsbnExistsAsync(string isbn, int? exceptId = null);
    // Saves the book, and its opening stock (if any) as the first stock movement.
    Task AddAsync(Book book, DateTime nowUtc);
    // rowVersion is the version the user saw when they opened the form. If the row
    // has changed since then, this throws a DomainException and saves nothing.
    Task UpdateAsync(Book book, byte[] rowVersion);
    Task SaveStockChangeAsync(Book book, StockMovement movement);
    Task<IReadOnlyList<StockMovementSummary>> GetMovementsAsync(int bookId);
}
