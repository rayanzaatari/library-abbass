namespace LibrarySystem.Application.Authors;

public interface IAuthorService
{
    Task<IReadOnlyList<AuthorSummary>> GetAllAsync();
    Task<AuthorSummary?> GetAsync(int id);
    Task CreateAsync(string name);

    // These two return false when the author doesn't exist.
    Task<bool> RenameAsync(int id, string name);
    Task<bool> DeleteAsync(int id);
}
