namespace LibrarySystem.Application.Authors;

// What the list and delete pages need to know about an author.
public record AuthorSummary(int Id, string Name, int BookCount);
