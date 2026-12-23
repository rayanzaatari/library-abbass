using System.Linq.Expressions;
using LibrarySystem.Application.Books;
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
        b.TotalCopies, b.AvailableCopies);

    public async Task<IReadOnlyList<BookSummary>> SearchAsync(string? search, int? categoryId)
    {
        // Each Where only adds to the query. The SQL is sent once, by ToListAsync.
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

        return await query.OrderBy(b => b.Title).ThenBy(b => b.Id).Select(ToSummary).ToListAsync();
    }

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
        await context.SaveChangesAsync();

        if (book.TotalCopies > 0)
        {
            context.StockMovements.Add(
                new StockMovement(book.Id, StockMovementType.Added, book.TotalCopies, nowUtc));
            await context.SaveChangesAsync();
        }

        await transaction.CommitAsync();
    }

    public async Task UpdateAsync(Book book)
    {
        context.Books.Update(book);
        await context.SaveChangesAsync();
    }
}
