using LibrarySystem.Application.Loans;
using LibrarySystem.Domain.Constants;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LibrarySystem.Infrastructure.Persistence;

// Fills an empty library with books, borrowers and loans to show in a demo.
// Program.cs calls it only in Development, and it does nothing if a book already exists.
public static class DemoDataSeeder
{
    private record DemoBook(string Isbn, string Title, string Author, string Category, int Copies);

    // The ISBNs of the Arabic and French titles are made up.
    private static readonly DemoBook[] Books =
    [
        new("9780132350884", "Clean Code", "Robert C. Martin", "Programming", 4),
        new("9780134494166", "Clean Architecture", "Robert C. Martin", "Programming", 2),
        new("9780135957059", "The Pragmatic Programmer", "David Thomas", "Programming", 3),
        new("9780134757599", "Refactoring", "Martin Fowler", "Programming", 2),
        new("9780321125217", "Domain-Driven Design", "Eric Evans", "Programming", 1),
        new("9781617294532", "C# in Depth", "Jon Skeet", "Programming", 3),
        new("9780747532699", "Harry Potter and the Philosopher's Stone", "J.K. Rowling", "Fantasy", 5),
        new("9780547928227", "The Hobbit", "J.R.R. Tolkien", "Fantasy", 3),
        new("9780451524935", "1984", "George Orwell", "Novels", 4),
        new("9780451526342", "Animal Farm", "George Orwell", "Novels", 2),
        new("9780141439518", "Pride and Prejudice", "Jane Austen", "Novels", 2),
        new("9780743273565", "The Great Gatsby", "F. Scott Fitzgerald", "Novels", 2),
        new("9780062316097", "Sapiens", "Yuval Noah Harari", "Science and history", 3),
        new("9780553380163", "A Brief History of Time", "Stephen Hawking", "Science and history", 2),
        new("9780345539434", "Cosmos", "Carl Sagan", "Science and history", 1),
        new("9990000000011", "النبي", "جبران خليل جبران", "Arabic literature", 3),
        new("9990000000028", "الأجنحة المتكسرة", "جبران خليل جبران", "Arabic literature", 2),
        new("9990000000035", "رجال في الشمس", "غسان كنفاني", "Arabic literature", 2),
        new("9990000000042", "موسم الهجرة إلى الشمال", "الطيب صالح", "Arabic literature", 2),
        new("9990000000059", "Le Petit Prince", "Antoine de Saint-Exupéry", "French literature", 4),
        new("9990000000066", "L'Étranger", "Albert Camus", "French literature", 2),
        new("9990000000073", "Les Misérables", "Victor Hugo", "French literature", 1),
    ];

    private static readonly (string Name, string Email)[] Borrowers =
    [
        ("Sara Haddad", "sara@library.local"),
        ("Karim Nasser", "karim@library.local"),
        ("Lea Khoury", "lea@library.local"),
        ("Omar Saleh", "omar@library.local"),
        ("Maya Fares", "maya@library.local"),
    ];

    // Borrower and book are positions in the lists above. More than 14 days ago is overdue.
    // Sara has two loans, so the demo can show a third being accepted and a fourth refused.
    private static readonly (int Borrower, int Book, int DaysAgo)[] OpenLoans =
    [
        (0, 7, 20), (0, 0, 3),
        (1, 0, 25), (1, 8, 10), (1, 15, 5),
        (2, 4, 13), (2, 19, 7), (2, 12, 1),
        (3, 6, 16), (3, 20, 2),
        (4, 2, 0),
    ];

    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<LibraryDbContext>();
        var password = services.GetRequiredService<IConfiguration>()["Seed:Demo:Password"];

        // The password of the demo borrowers comes from user secrets, like the Admin's.
        if (string.IsNullOrWhiteSpace(password) || await context.Books.AnyAsync()) return;

        var nowUtc = services.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;
        var loanDays = services.GetRequiredService<LoanSettings>().LoanDays;

        // If one step fails, nothing is saved and the next start tries again.
        await using var transaction = await context.Database.BeginTransactionAsync();
        var borrowerIds = await AddBorrowersAsync(services.GetRequiredService<UserManager<ApplicationUser>>(), password);
        var books = await AddBooksAsync(context, nowUtc.AddDays(-90));
        AddLoans(context, books, borrowerIds, nowUtc, loanDays);
        await context.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    private static async Task<List<string>> AddBorrowersAsync(UserManager<ApplicationUser> userManager, string password)
    {
        var ids = new List<string>();
        foreach (var (name, email) in Borrowers)
        {
            var user = await userManager.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, FullName = name };
                EnsureSucceeded(await userManager.CreateAsync(user, password));
                EnsureSucceeded(await userManager.AddToRoleAsync(user, AppRoles.Borrower));
            }
            ids.Add(user.Id);
        }
        return ids;
    }

    private static async Task<List<Book>> AddBooksAsync(LibraryDbContext context, DateTime addedAtUtc)
    {
        // Use the authors and categories that already exist, because a category name is unique.
        var authors = await FindOrAddAsync(context, context.Authors, a => a.Name, Books.Select(b => b.Author), name => new Author(name));
        var categories = await FindOrAddAsync(context, context.Categories, c => c.Name, Books.Select(b => b.Category), name => new Category(name));

        var books = new List<Book>();
        foreach (var demo in Books)
        {
            var book = new Book(demo.Isbn, demo.Title, authors[demo.Author].Id, categories[demo.Category].Id);
            book.AddCopies(demo.Copies);
            books.Add(book);
        }
        context.AddRange(books);
        await context.SaveChangesAsync();   // gives every book its Id

        context.AddRange(books.Select(b => new StockMovement(
            b.Id, StockMovementType.Added, StockMovementReason.OpeningStock, b.TotalCopies, addedAtUtc)));
        return books;
    }

    private static void AddLoans(
        LibraryDbContext context, List<Book> books, List<string> borrowerIds, DateTime nowUtc, int loanDays)
    {
        foreach (var (borrower, book, daysAgo) in OpenLoans)
        {
            books[book].CheckOut();
            context.Add(new Loan(books[book].Id, borrowerIds[borrower], nowUtc.AddDays(-daysAgo), loanDays));
        }

        // Twelve returned loans for the first borrower, so "My loans" has a second page.
        for (var i = 0; i < 12; i++)
        {
            var loan = new Loan(books[i + 8].Id, borrowerIds[0], nowUtc.AddDays(-80 + i * 4), loanDays);
            loan.Return(loan.BorrowedAtUtc.AddDays(10));
            context.Add(loan);
        }
    }

    private static async Task<Dictionary<string, T>> FindOrAddAsync<T>(
        LibraryDbContext context, DbSet<T> table, Func<T, string> getName, IEnumerable<string> names, Func<string, T> create)
        where T : class
    {
        var found = new Dictionary<string, T>();
        foreach (var item in await table.ToListAsync()) found.TryAdd(getName(item), item);

        foreach (var name in names.Distinct().Where(name => !found.ContainsKey(name)).ToList())
        {
            found[name] = create(name);
            table.Add(found[name]);
        }
        await context.SaveChangesAsync();
        return found;
    }

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (result.Succeeded) return;

        var errors = string.Join(" ", result.Errors.Select(e => e.Description));
        throw new InvalidOperationException($"Could not add the demo borrowers: {errors}");
    }
}
