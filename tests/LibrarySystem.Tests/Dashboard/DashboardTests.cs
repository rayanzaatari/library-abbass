using LibrarySystem.Application.Dashboard;
using LibrarySystem.Domain.Entities;
using LibrarySystem.Infrastructure.Identity;
using LibrarySystem.Infrastructure.Persistence.Repositories;
using LibrarySystem.Tests.Fakes;

namespace LibrarySystem.Tests.Dashboard;

public class DashboardTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 30, 0, TimeSpan.Zero);

    [Fact]
    public async Task An_empty_library_shows_zeros()
    {
        using var database = new TestDatabase();
        using var context = database.CreateContext();

        var summary = await new DashboardService(new DashboardRepository(context), new FakeClock(Now)).GetSummaryAsync();

        Assert.Equal(new DashboardSummary(0, 0, 0, 0), summary);
    }

    [Fact]
    public async Task It_counts_books_copies_and_loans_that_are_not_returned()
    {
        using var database = new TestDatabase();
        using var context = database.CreateContext();
        var author = new Author("Author");
        var category = new Category("Category");
        var borrower = new ApplicationUser { FullName = "Borrower" };
        context.AddRange(author, category, borrower);
        context.SaveChanges();
        var first = new Book("1", "First", author.Id, category.Id);
        var second = new Book("2", "Second", author.Id, category.Id);
        first.AddCopies(5);
        second.AddCopies(2);
        context.AddRange(first, second);
        context.SaveChanges();

        var now = Now.UtcDateTime;
        var returned = new Loan(first.Id, borrower.Id, now.AddDays(-30), loanDays: 14);
        returned.Return(now);
        context.AddRange(
            returned,
            new Loan(first.Id, borrower.Id, now.AddDays(-20), loanDays: 14),   // overdue
            new Loan(second.Id, borrower.Id, now, loanDays: 14));
        context.SaveChanges();

        var summary = await new DashboardService(new DashboardRepository(context), new FakeClock(Now)).GetSummaryAsync();

        Assert.Equal(new DashboardSummary(Books: 2, AvailableCopies: 7, ActiveLoans: 2, OverdueLoans: 1), summary);
    }
}
