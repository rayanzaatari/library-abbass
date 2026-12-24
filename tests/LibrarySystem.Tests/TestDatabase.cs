using LibrarySystem.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Tests;

// A small SQLite database in memory, so the tests run anywhere without SQL Server.
// It has the real tables and rules, and it disappears when the test ends.
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    public TestDatabase()
    {
        _connection.Open();
        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    // Use a new context to check what was really saved, not what is still in memory.
    public LibraryDbContext CreateContext() =>
        new SqliteLibraryDbContext(
            new DbContextOptionsBuilder<LibraryDbContext>().UseSqlite(_connection).Options);

    public void Dispose() => _connection.Dispose();

    private class SqliteLibraryDbContext(DbContextOptions<LibraryDbContext> options) : LibraryDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            // SQL Server fills RowVersion by itself. SQLite needs a default value.
            builder.Entity<Domain.Entities.Book>()
                .Property(b => b.RowVersion).HasDefaultValueSql("randomblob(8)");
        }
    }
}
