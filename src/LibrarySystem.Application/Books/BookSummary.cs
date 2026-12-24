namespace LibrarySystem.Application.Books;

// What the list, details and edit pages need to know about a book.
public record BookSummary(
    int Id,
    string Isbn,
    string Title,
    int AuthorId,
    string AuthorName,
    int CategoryId,
    string CategoryName,
    int TotalCopies,
    int AvailableCopies,
    byte[] RowVersion);
