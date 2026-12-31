namespace LibrarySystem.Application.Common;

// One page of a longer list, and what the page needs to know to draw the pager.
public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => Paging.CountPages(TotalCount, PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
