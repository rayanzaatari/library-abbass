using LibrarySystem.Application.Common;

namespace LibrarySystem.Web.Models.Shared;

// What _Pager.cshtml needs. RouteValues keeps the search or filter in the page links.
public class PagerViewModel
{
    public int Page { get; init; }
    public int TotalPages { get; init; }
    public bool HasPrevious { get; init; }
    public bool HasNext { get; init; }
    public Dictionary<string, string> RouteValues { get; init; } = [];

    public static PagerViewModel From<T>(PagedResult<T> result, Dictionary<string, string>? routeValues = null) => new()
    {
        Page = result.Page,
        TotalPages = result.TotalPages,
        HasPrevious = result.HasPrevious,
        HasNext = result.HasNext,
        RouteValues = routeValues ?? [],
    };
}
