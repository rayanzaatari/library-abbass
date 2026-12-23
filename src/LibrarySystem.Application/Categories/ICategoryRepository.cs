using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Categories;

// What the application needs from the database. The EF Core code that does it
// is in Infrastructure, so this layer doesn't know which database is used.
public interface ICategoryRepository
{
    Task<IReadOnlyList<CategorySummary>> GetAllAsync();
    Task<CategorySummary?> GetSummaryAsync(int id);
    Task<Category?> GetByIdAsync(int id);
    Task<bool> HasBooksAsync(int id);
    // exceptId skips the category being edited, so it doesn't clash with itself.
    Task<bool> NameExistsAsync(string name, int? exceptId = null);
    Task AddAsync(Category category);
    Task UpdateAsync(Category category);
    Task DeleteAsync(Category category);
}
