using LibrarySystem.Application.Categories;
using LibrarySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Infrastructure.Persistence.Repositories;

public class CategoryRepository(LibraryDbContext context) : ICategoryRepository
{
    public async Task<IReadOnlyList<CategorySummary>> GetAllAsync() =>
        await context.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategorySummary(c.Id, c.Name, context.Books.Count(b => b.CategoryId == c.Id)))
            .ToListAsync();

    public Task<CategorySummary?> GetSummaryAsync(int id) =>
        context.Categories
            .Where(c => c.Id == id)
            .Select(c => new CategorySummary(c.Id, c.Name, context.Books.Count(b => b.CategoryId == c.Id)))
            .FirstOrDefaultAsync();

    public Task<Category?> GetByIdAsync(int id) =>
        context.Categories.FirstOrDefaultAsync(c => c.Id == id);

    public Task<bool> HasBooksAsync(int id) =>
        context.Books.AnyAsync(b => b.CategoryId == id);

    public Task<bool> NameExistsAsync(string name, int? exceptId = null) =>
        context.Categories.AnyAsync(c => c.Name == name && c.Id != exceptId);

    public async Task AddAsync(Category category)
    {
        context.Categories.Add(category);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Category category)
    {
        context.Categories.Update(category);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Category category)
    {
        context.Categories.Remove(category);
        await context.SaveChangesAsync();
    }
}
