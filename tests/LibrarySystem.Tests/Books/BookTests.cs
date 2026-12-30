using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Tests.Books;

public class BookTests
{
    [Fact]
    public void A_new_book_has_no_copies()
    {
        var book = CreateBook(copies: 0);

        AssertStock(book, total: 0, available: 0);
    }

    [Fact]
    public void Adding_copies_raises_total_and_available()
    {
        var book = CreateBook(copies: 2);

        book.AddCopies(3);

        AssertStock(book, total: 5, available: 5);
    }

    [Fact]
    public void Removing_copies_lowers_total_and_available()
    {
        var book = CreateBook(copies: 5);

        book.RemoveCopies(2);

        AssertStock(book, total: 3, available: 3);
    }

    [Fact]
    public void Copies_on_loan_cannot_be_removed()
    {
        var book = CreateBook(copies: 3);
        book.CheckOut();

        var error = Assert.Throws<DomainException>(() => book.RemoveCopies(3));

        Assert.Equal("Stock_NotEnoughAvailable", error.Code);
        AssertStock(book, total: 3, available: 2);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void A_quantity_below_one_is_refused(int quantity)
    {
        var book = CreateBook(copies: 2);

        var addError = Assert.Throws<DomainException>(() => book.AddCopies(quantity));
        var removeError = Assert.Throws<DomainException>(() => book.RemoveCopies(quantity));

        Assert.Equal("Stock_QuantityMustBePositive", addError.Code);
        Assert.Equal("Stock_QuantityMustBePositive", removeError.Code);
        AssertStock(book, total: 2, available: 2);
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
