using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Tests.Entities;

// Empty names, titles and ISBNs must give a DomainException, which the pages can
// show as a message. Any other exception would end up as an error page.
public class RequiredTextTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_text_is_refused(string? empty)
    {
        AssertRefused("Author_NameRequired", () => new Author(empty!));
        AssertRefused("Author_NameRequired", () => new Author("Rowling").Rename(empty!));
        AssertRefused("Category_NameRequired", () => new Category(empty!));
        AssertRefused("Category_NameRequired", () => new Category("Fantasy").Rename(empty!));
        AssertRefused("Book_IsbnRequired", () => new Book(empty!, "Clean Code", 1, 1));
        AssertRefused("Book_TitleRequired", () => new Book("9780132350884", empty!, 1, 1));
    }

    [Fact]
    public void Isbn_with_only_hyphens_is_refused() =>
        AssertRefused("Book_IsbnRequired", () => new Book("- - -", "Clean Code", 1, 1));

    [Fact]
    public void Refused_update_leaves_the_book_as_it_was()
    {
        var book = new Book("9780132350884", "Clean Code", 1, 1);

        AssertRefused("Book_TitleRequired", () => book.UpdateDetails("111", "", 2, 2));

        Assert.Equal("9780132350884", book.Isbn);
        Assert.Equal("Clean Code", book.Title);
    }

    private static void AssertRefused(string code, Action action) =>
        Assert.Equal(code, Assert.Throws<DomainException>(action).Code);
}
