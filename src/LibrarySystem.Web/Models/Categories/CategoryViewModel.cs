using LibrarySystem.Application.Categories;

namespace LibrarySystem.Web.Models.Categories;

// One category as shown on the list and delete pages.
public class CategoryViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int BookCount { get; init; }
    public bool HasBooks => BookCount > 0;

    public static CategoryViewModel From(CategorySummary category) =>
        new() { Id = category.Id, Name = category.Name, BookCount = category.BookCount };
}
