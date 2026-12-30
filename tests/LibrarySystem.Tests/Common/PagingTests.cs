using LibrarySystem.Application.Common;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Persistence.Repositories;

namespace LibrarySystem.Tests.Common;

public class PagingTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(10, 1)]
    [InlineData(11, 2)]
    [InlineData(21, 3)]
    public void The_number_of_pages_is_rounded_up(int items, int expectedPages) =>
        Assert.Equal(expectedPages, Paging.CountPages(items, pageSize: 10));

    [Theory]
    [InlineData(1, 1, 5, false, true)]
    [InlineData(2, 2, 5, true, true)]
    [InlineData(3, 3, 2, true, false)]
    [InlineData(-4, 1, 5, false, true)]               // before the first page
    [InlineData(int.MaxValue, 3, 2, true, false)]     // after the last page
    public async Task A_page_has_only_its_own_books(
        int asked, int expectedPage, int expectedBooks, bool hasPrevious, bool hasNext)
    {
        using var database = new TestDatabase();
        using var context = database.CreateContext();
        var author = new Author("Author");
        var category = new Category("Category");
        context.AddRange(author, category);
        context.SaveChanges();
        context.AddRange(Enumerable.Range(1, 12)
            .Select(i => new Book($"97800000000{i:00}", $"Book {i:00}", author.Id, category.Id)));
        context.SaveChanges();

        var result = await new BookRepository(context).SearchAsync(null, null, asked, pageSize: 5);

        Assert.Equal(expectedPage, result.Page);
        Assert.Equal(expectedBooks, result.Items.Count);
        Assert.Equal($"Book {(expectedPage - 1) * 5 + 1:00}", result.Items[0].Title);
        Assert.Equal((12, 3), (result.TotalCount, result.TotalPages));
        Assert.Equal((hasPrevious, hasNext), (result.HasPrevious, result.HasNext));
    }
}
