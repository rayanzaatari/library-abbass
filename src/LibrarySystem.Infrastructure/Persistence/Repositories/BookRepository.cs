using System.Linq.Expressions;
using LibrarySystem.Application.Books;
using LibrarySystem.Application.Common;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Infrastructure.Persistence.Repositories;

public class BookRepository(LibraryDbContext context) : IBookRepository
{
    // Tells EF Core which columns to read, joining the author and category names.
    private static readonly Expression<Func<Book, BookSummary>> ToSummary = b => new BookSummary(
        b.Id, b.Isbn, b.Title,
        b.AuthorId, b.Author!.Name,
        b.CategoryId, b.Category!.Name,
        b.TotalCopies, b.AvailableCopies,
        b.RowVersion);

    public async Task<PagedResult<BookSummary>> SearchAsync(string? search, int? categoryId, int page, int pageSize)
    {
        // Each Where only adds to the query. The SQL is sent by ToPagedAsync.
        IQueryable<Book> query = context.Books;

        if (search is not null)
        {
            // ISBNs are stored without hyphens, so remove them from the search too.
            var isbn = Book.NormalizeIsbn(search);
            query = query.Where(b =>
                b.Title.Contains(search) ||
                b.Author!.Name.Contains(search) ||
                (isbn != "" && b.Isbn.Contains(isbn)));
        }

        if (categoryId is not null)
        {
            query = query.Where(b => b.CategoryId == categoryId);
        }

        return await query.OrderBy(b => b.Title).ThenBy(b => b.Id).Select(ToSummary).ToPagedAsync(page, pageSize);
    }

    public async Task<IReadOnlyList<BookSummary>> GetAllAsync() =>
        await context.Books.OrderBy(b => b.Title).ThenBy(b => b.Id).Select(ToSummary).ToListAsync();

    public Task<BookSummary?> GetSummaryAsync(int id) =>
        context.Books.Where(b => b.Id == id).Select(ToSummary).FirstOrDefaultAsync();

    public Task<Book?> GetByIdAsync(int id) =>
        context.Books.FirstOrDefaultAsync(b => b.Id == id);

    public Task<bool> IsbnExistsAsync(string isbn, int? exceptId = null) =>
        context.Books.AnyAsync(b => b.Isbn == isbn && b.Id != exceptId);

    public async Task AddAsync(Book book, DateTime nowUtc)
    {
        // The movement needs the book's Id, which only exists after the first save.
        // The transaction makes the two saves succeed or fail together.
        await using var transaction = await context.Database.BeginTransactionAsync();

        context.Books.Add(book);
        await SaveBookAsync();

        if (book.TotalCopies > 0)
        {
            context.StockMovements.Add(
                new StockMovement(
                    book.Id, StockMovementType.Added, StockMovementReason.OpeningStock, book.TotalCopies, nowUtc));
            await context.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }

    public async Task UpdateAsync(Book book, byte[] rowVersion)
    {
        context.Books.Update(book);
        // EF Core adds "WHERE RowVersion = <original value>" to the UPDATE. Use the
        // version from the form, not the one read a moment ago, to notice a change
        // that was made while the form was open.
        context.Entry(book).Property(b => b.RowVersion).OriginalValue = rowVersion;
        await SaveBookAsync();
    }

    public async Task SaveStockChangeAsync(Book book, StockMovement movement)
    {
        context.Books.Update(book);
        context.StockMovements.Add(movement);
        await SaveBookAsync();
    }

    public async Task<IReadOnlyList<StockMovementSummary>> GetMovementsAsync(int bookId) =>
        await context.StockMovements
            .Where(m => m.BookId == bookId)
            .OrderByDescending(m => m.CreatedAtUtc).ThenByDescending(m => m.Id)
            .Select(m => new StockMovementSummary(m.Type, m.Reason, m.Quantity, m.CreatedAtUtc))
            .ToListAsync();

    // Turns the two database errors a user can cause into messages they can read.
    private async Task SaveBookAsync()
    {
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException("Book_ChangedByOther");
        }
        // BookService already checks the ISBN, but two people can pass that check at
        // the same moment. The unique index on Isbn then refuses the second one.
        catch (DbUpdateException ex) when (ex.IsDuplicateKey())
        {
            throw new DomainException("Book_IsbnTaken");
        }
    }
}
