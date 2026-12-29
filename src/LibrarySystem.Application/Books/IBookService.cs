using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Books;

public interface IBookService
{
    Task<IReadOnlyList<BookSummary>> SearchAsync(string? search, int? categoryId);
    Task<BookSummary?> GetAsync(int id);
    Task CreateAsync(string isbn, string title, int authorId, int categoryId, int openingStock);

    // Returns false when the book doesn't exist.
    Task<bool> UpdateAsync(int id, string isbn, string title, int authorId, int categoryId, byte[] rowVersion);

    Task<IReadOnlyList<StockMovementSummary>> GetMovementsAsync(int bookId);
    Task<bool> AddCopiesAsync(int id, int quantity, StockMovementReason reason);
    Task<bool> RemoveCopiesAsync(int id, int quantity, StockMovementReason reason);
}
