using LibrarySystem.Application.Dashboard;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Infrastructure.Persistence.Repositories;

public class DashboardRepository(LibraryDbContext context) : IDashboardRepository
{
    // The database does the counting, so no book or loan is loaded into memory.
    public async Task<DashboardSummary> GetSummaryAsync(DateTime nowUtc)
    {
        var active = context.Loans.Where(l => l.ReturnedAtUtc == null);

        return new DashboardSummary(
            Books: await context.Books.CountAsync(),
            AvailableCopies: await context.Books.SumAsync(b => b.AvailableCopies),
            ActiveLoans: await active.CountAsync(),
            OverdueLoans: await active.CountAsync(l => l.DueAtUtc < nowUtc));
    }
}
