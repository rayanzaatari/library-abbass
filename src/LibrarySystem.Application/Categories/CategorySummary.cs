namespace LibrarySystem.Application.Categories;

// What the list and delete pages need to know about a category.
public record CategorySummary(int Id, string Name, int BookCount);
