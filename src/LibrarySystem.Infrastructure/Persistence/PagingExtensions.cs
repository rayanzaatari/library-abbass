using LibrarySystem.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace LibrarySystem.Infrastructure.Persistence;

internal static class PagingExtensions
{
    // Sends two queries: one counts the rows, the other reads only the rows of one page.
    // The query must already be sorted, or the database may return the rows in any order.
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, int page, int pageSize)
    {
        var total = await query.CountAsync();

        // The page number comes from the URL, so it can be anything. Use the nearest real page.
        page = Math.Clamp(page, 1, Paging.CountPages(total, pageSize));

        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedResult<T>(items, page, pageSize, total);
    }
}
