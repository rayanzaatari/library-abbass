using LibrarySystem.Application.Authors;
using LibrarySystem.Domain.Common;
using LibrarySystem.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Infrastructure.Persistence.Repositories;

public class AuthorRepository(LibraryDbContext context) : IAuthorRepository
{
    public async Task<IReadOnlyList<AuthorSummary>> GetAllAsync() =>
        await context.Authors
            .OrderBy(a => a.Name)
            .Select(a => new AuthorSummary(a.Id, a.Name, context.Books.Count(b => b.AuthorId == a.Id)))
            .ToListAsync();

    public Task<AuthorSummary?> GetSummaryAsync(int id) =>
        context.Authors
            .Where(a => a.Id == id)
            .Select(a => new AuthorSummary(a.Id, a.Name, context.Books.Count(b => b.AuthorId == a.Id)))
            .FirstOrDefaultAsync();

    public Task<Author?> GetByIdAsync(int id) =>
        context.Authors.FirstOrDefaultAsync(a => a.Id == id);

    public Task<bool> HasBooksAsync(int id) =>
        context.Books.AnyAsync(b => b.AuthorId == id);

    public async Task AddAsync(Author author)
    {
        context.Authors.Add(author);
        await context.SaveChangesAsync();
    }

    public async Task UpdateAsync(Author author)
    {
        context.Authors.Update(author);
        await context.SaveChangesAsync();
    }

    public async Task DeleteAsync(Author author)
    {
        context.Authors.Remove(author);
        try
        {
            await context.SaveChangesAsync();
        }
        // AuthorService already checks for books, but one can be added at the same moment.
        // The foreign key then refuses the delete.
        catch (DbUpdateException ex) when (ex.IsStillInUse())
        {
            throw new DomainException("Author_HasBooks");
        }
    }
}
