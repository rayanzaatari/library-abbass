using LibrarySystem.Application.Authors;
using LibrarySystem.Application.Categories;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Books;

// The rules for books. When a rule is broken it throws a DomainException
// whose code is also the name of the message in the resource files.
public class BookService(
    IBookRepository books,
    IAuthorRepository authors,
    ICategoryRepository categories,
    TimeProvider clock) : IBookService
{
    public Task<IReadOnlyList<BookSummary>> SearchAsync(string? search, int? categoryId)
    {
        search = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        return books.SearchAsync(search, categoryId);
    }

    public Task<BookSummary?> GetAsync(int id) => books.GetSummaryAsync(id);

    public async Task CreateAsync(string isbn, string title, int authorId, int categoryId, int openingStock)
    {
        var book = new Book(isbn, title, authorId, categoryId);
        await EnsureValidAsync(book);

        // A book may start with no copies. AddCopies refuses zero, so skip it then.
        if (openingStock != 0) book.AddCopies(openingStock);

        await books.AddAsync(book, clock.GetUtcNow().UtcDateTime);
    }

    public async Task<bool> UpdateAsync(
        int id, string isbn, string title, int authorId, int categoryId, byte[] rowVersion)
    {
        var book = await books.GetByIdAsync(id);
        if (book is null) return false;

        book.UpdateDetails(isbn, title, authorId, categoryId);
        await EnsureValidAsync(book, exceptId: id);
        await books.UpdateAsync(book, rowVersion);
        return true;
    }

    private async Task EnsureValidAsync(Book book, int? exceptId = null)
    {
        if (await books.IsbnExistsAsync(book.Isbn, exceptId)) throw new DomainException("Book_IsbnTaken");

        // The author or category could have been deleted while the form was open.
        if (await authors.GetByIdAsync(book.AuthorId) is null) throw new DomainException("Book_AuthorNotFound");
        if (await categories.GetByIdAsync(book.CategoryId) is null) throw new DomainException("Book_CategoryNotFound");
    }
}
