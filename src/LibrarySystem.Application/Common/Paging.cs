namespace LibrarySystem.Application.Common;

public static class Paging
{
    public const int PageSize = 10;

    // 21 items with 10 per page need 3 pages. An empty list still has one (empty) page.
    public static int CountPages(int totalCount, int pageSize) =>
        Math.Max(1, (int)Math.Ceiling(totalCount / (double)pageSize));
}
