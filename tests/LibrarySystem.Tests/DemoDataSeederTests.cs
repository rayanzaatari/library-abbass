using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Identity;
using LibrarySystem.Infrastructure.Persistence;
using LibrarySystem.Tests.Fakes;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibrarySystem.Tests;

public sealed class DemoDataSeederTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 30, 0, TimeSpan.Zero);

    private readonly TestDatabase _database = new();

    public void Dispose() => _database.Dispose();

    [Fact]
    public async Task The_demo_data_follows_the_rules_of_the_library()
    {
        await SeedAsync("Demo_Pass1!");

        using var context = _database.CreateContext();
        var books = await context.Books.ToListAsync();
        var open = await context.Loans.Where(l => l.ReturnedAtUtc == null).ToListAsync();

        Assert.True(books.Count > 10, "The catalogue needs a second page.");
        Assert.True(open.Count > 10, "The loan list needs a second page.");
        Assert.Contains(open, l => l.IsOverdue(Now.UtcDateTime));
        Assert.All(open.GroupBy(l => l.BorrowerId), loans => Assert.True(loans.Count() <= new LoanSettings().MaxActiveLoans));
        Assert.All(books, b => Assert.Equal(b.TotalCopies - open.Count(l => l.BookId == b.Id), b.AvailableCopies));
        Assert.Equal(books.Sum(b => b.TotalCopies), await context.StockMovements.SumAsync(m => m.Quantity));
    }

    [Fact]
    public async Task Running_it_twice_adds_nothing_the_second_time()
    {
        await SeedAsync("Demo_Pass1!");
        await SeedAsync("Demo_Pass1!");

        using var context = _database.CreateContext();
        Assert.Equal(5, await context.Users.CountAsync());
        Assert.Equal(await context.Books.CountAsync(), await context.StockMovements.CountAsync());
    }

    [Fact]
    public async Task A_library_that_already_has_books_is_left_alone()
    {
        using (var context = _database.CreateContext())
        {
            var author = new Author("Author");
            var category = new Category("Category");
            context.AddRange(author, category);
            context.SaveChanges();
            context.Add(new Book("1", "Mine", author.Id, category.Id));
            context.SaveChanges();
        }

        await SeedAsync("Demo_Pass1!");

        using var saved = _database.CreateContext();
        Assert.Equal("Mine", (await saved.Books.SingleAsync()).Title);
        Assert.Empty(await saved.Users.ToListAsync());
    }

    [Fact]
    public async Task Without_a_password_nothing_is_added()
    {
        await SeedAsync(password: null);

        using var context = _database.CreateContext();
        Assert.Empty(await context.Books.ToListAsync());
    }

    private async Task SeedAsync(string? password)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection([new("Seed:Demo:Password", password)]).Build());
        services.AddSingleton<TimeProvider>(new FakeClock(Now));
        services.AddSingleton(new LoanSettings());
        services.AddScoped(_ => _database.CreateContext());
        services.AddIdentityCore<ApplicationUser>().AddRoles<IdentityRole>().AddEntityFrameworkStores<LibraryDbContext>();

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roles.RoleExistsAsync(AppRoles.Borrower)) await roles.CreateAsync(new IdentityRole(AppRoles.Borrower));

        await DemoDataSeeder.SeedAsync(scope.ServiceProvider);
    }
}
