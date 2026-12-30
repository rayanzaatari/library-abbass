using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Authors;

// What the application needs from the database. The EF Core code that does it
// is in Infrastructure, so this layer doesn't know which database is used.
public interface IAuthorRepository
{
    Task<IReadOnlyList<AuthorSummary>> GetAllAsync();
    Task<AuthorSummary?> GetSummaryAsync(int id);
    Task<Author?> GetByIdAsync(int id);
    Task<bool> HasBooksAsync(int id);
    Task AddAsync(Author author);
    Task UpdateAsync(Author author);
    Task DeleteAsync(Author author);
}
