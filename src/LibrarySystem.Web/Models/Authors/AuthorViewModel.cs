using LibrarySystem.Application.Authors;

namespace LibrarySystem.Web.Models.Authors;

// One author as shown on the list and delete pages.
public class AuthorViewModel
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public int BookCount { get; init; }
    public bool HasBooks => BookCount > 0;

    public static AuthorViewModel From(AuthorSummary author) =>
        new() { Id = author.Id, Name = author.Name, BookCount = author.BookCount };
}
