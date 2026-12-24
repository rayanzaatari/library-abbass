namespace LibrarySystem.Application.Categories;

public interface ICategoryService
{
    Task<IReadOnlyList<CategorySummary>> GetAllAsync();
    Task<CategorySummary?> GetAsync(int id);
    Task CreateAsync(string name);

    // These two return false when the category doesn't exist.
    Task<bool> RenameAsync(int id, string name);
    Task<bool> DeleteAsync(int id);
}
