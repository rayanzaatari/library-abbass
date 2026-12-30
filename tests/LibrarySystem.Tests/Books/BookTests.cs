using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Tests.Books;

// StockTests checks AddCopies and RemoveCopies. These tests check what a loan does to the stock.
public class BookTests
{
    [Fact]
    public void A_new_book_has_no_copies()
    {
        var book = CreateBook(copies: 0);

        AssertStock(book, total: 0, available: 0);
    }

    [Fact]
    public void Checking_out_takes_one_available_copy_and_keeps_the_total()
    {
        var book = CreateBook(copies: 2);

        book.CheckOut();

        AssertStock(book, total: 2, available: 1);
    }

    [Fact]
    public void Checking_out_with_no_copies_left_is_refused()
    {
        var book = CreateBook(copies: 1);
        book.CheckOut();

        var error = Assert.Throws<DomainException>(() => book.CheckOut());

        Assert.Equal("Loan_NoCopies", error.Code);
        AssertStock(book, total: 1, available: 0);
    }

    [Fact]
    public void Checking_in_puts_the_copy_back()
    {
        var book = CreateBook(copies: 2);
        book.CheckOut();

        book.CheckIn();

        AssertStock(book, total: 2, available: 2);
    }

    [Fact]
    public void Checking_in_when_nothing_is_on_loan_is_refused()
    {
        var book = CreateBook(copies: 2);

        var error = Assert.Throws<DomainException>(() => book.CheckIn());

        Assert.Equal("Loan_NothingToReturn", error.Code);
        AssertStock(book, total: 2, available: 2);
    }

    private static Book CreateBook(int copies)
    {
        var book = new Book("9780132350884", "Clean Code", authorId: 1, categoryId: 1);
        if (copies > 0) book.AddCopies(copies);
        return book;
    }

    private static void AssertStock(Book book, int total, int available)
    {
        Assert.Equal(total, book.TotalCopies);
        Assert.Equal(available, book.AvailableCopies);
    }
}
