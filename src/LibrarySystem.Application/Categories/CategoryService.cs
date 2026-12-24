using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Categories;

// The rules for categories. When a rule is broken it throws a DomainException
// whose code is also the name of the message in the resource files.
public class CategoryService(ICategoryRepository repository) : ICategoryService
{
    public Task<IReadOnlyList<CategorySummary>> GetAllAsync() => repository.GetAllAsync();

    public Task<CategorySummary?> GetAsync(int id) => repository.GetSummaryAsync(id);

    public async Task CreateAsync(string name)
    {
        var category = new Category(name);
        await EnsureNameIsFreeAsync(category.Name);
        await repository.AddAsync(category);
    }

    public async Task<bool> RenameAsync(int id, string name)
    {
        var category = await repository.GetByIdAsync(id);
        if (category is null) return false;

        category.Rename(name);
        await EnsureNameIsFreeAsync(category.Name, exceptId: id);
        await repository.UpdateAsync(category);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var category = await repository.GetByIdAsync(id);
        if (category is null) return false;

        if (await repository.HasBooksAsync(id)) throw new DomainException("Category_HasBooks");

        await repository.DeleteAsync(category);
        return true;
    }

    private async Task EnsureNameIsFreeAsync(string name, int? exceptId = null)
    {
        if (await repository.NameExistsAsync(name, exceptId)) throw new DomainException("Category_NameTaken");
    }
}
