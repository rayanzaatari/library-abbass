using LibrarySystem.Application.Books;

namespace LibrarySystem.Web.Models.Books;

// One book as shown on the list and details pages.
public class BookViewModel
{
    public int Id { get; init; }
    public string Isbn { get; init; } = string.Empty;
    public string Title { get; init; } = string.Empty;
    public string AuthorName { get; init; } = string.Empty;
    public string CategoryName { get; init; } = string.Empty;
    public int TotalCopies { get; init; }
    public int AvailableCopies { get; init; }
    public bool IsAvailable => AvailableCopies > 0;

    public static BookViewModel From(BookSummary book) => new()
    {
        Id = book.Id,
        Isbn = book.Isbn,
        Title = book.Title,
        AuthorName = book.AuthorName,
        CategoryName = book.CategoryName,
        TotalCopies = book.TotalCopies,
        AvailableCopies = book.AvailableCopies,
    };
}
