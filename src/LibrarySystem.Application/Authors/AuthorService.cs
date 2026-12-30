using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Authors;

// The rules for authors. When a rule is broken it throws a DomainException
// whose code is also the name of the message in the resource files.
public class AuthorService(IAuthorRepository repository) : IAuthorService
{
    public Task<IReadOnlyList<AuthorSummary>> GetAllAsync() => repository.GetAllAsync();

    public Task<AuthorSummary?> GetAsync(int id) => repository.GetSummaryAsync(id);

    public async Task CreateAsync(string name)
    {
        var author = new Author(name);
        await repository.AddAsync(author);
    }

    public async Task<bool> RenameAsync(int id, string name)
    {
        var author = await repository.GetByIdAsync(id);
        if (author is null) return false;

        author.Rename(name);
        await repository.UpdateAsync(author);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var author = await repository.GetByIdAsync(id);
        if (author is null) return false;

        if (await repository.HasBooksAsync(id)) throw new DomainException("Author_HasBooks");

        await repository.DeleteAsync(author);
        return true;
    }
}
