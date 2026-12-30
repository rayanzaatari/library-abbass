using LibrarySystem.Domain.Common;

namespace LibrarySystem.Domain.Entities;

public class Book
{
    private Book() { }

    public Book(string isbn, string title, int authorId, int categoryId)
    {
        UpdateDetails(isbn, title, authorId, categoryId);
    }

    public int Id { get; private set; }
    public string Isbn { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public int AuthorId { get; private set; }
    public Author? Author { get; private set; }
    public int CategoryId { get; private set; }
    public Category? Category { get; private set; }
    public int TotalCopies { get; private set; }
    public int AvailableCopies { get; private set; }
    public byte[] RowVersion { get; private set; } = [];

    public void UpdateDetails(string isbn, string title, int authorId, int categoryId)
    {
        // Check the ISBN after removing hyphens, so "---" counts as empty too.
        var normalizedIsbn = NormalizeIsbn(isbn ?? "");
        if (normalizedIsbn == "") throw new DomainException("Book_IsbnRequired");
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("Book_TitleRequired");

        Isbn = normalizedIsbn;
        Title = title.Trim();
        AuthorId = authorId;
        CategoryId = categoryId;
    }

    // "978-0-13-235088-4" and "9780132350884" are the same ISBN, so keep one form.
    // Without this, the same book could be added twice.
    public static string NormalizeIsbn(string isbn) =>
        isbn.Replace("-", "").Replace(" ", "").Trim().ToUpperInvariant();

    public void AddCopies(int quantity)
    {
        EnsurePositive(quantity);
        TotalCopies += quantity;
        AvailableCopies += quantity;
    }

    public void RemoveCopies(int quantity)
    {
        EnsurePositive(quantity);
        if (quantity > AvailableCopies) throw new DomainException("Stock_NotEnoughAvailable");
        TotalCopies -= quantity;
        AvailableCopies -= quantity;
    }

    public void CheckOut()
    {
        if (AvailableCopies == 0) throw new DomainException("Loan_NoCopies");
        AvailableCopies--;
    }

    public void CheckIn()
    {
        if (AvailableCopies >= TotalCopies) throw new DomainException("Loan_NothingToReturn");
        AvailableCopies++;
    }

    private static void EnsurePositive(int quantity)
    {
        if (quantity <= 0) throw new DomainException("Stock_QuantityMustBePositive");
    }
}
