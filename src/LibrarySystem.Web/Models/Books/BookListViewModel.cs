using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibrarySystem.Web.Models.Books;

// The catalogue page: the search form and the books it found.
public class BookListViewModel
{
    public string? Search { get; init; }
    public int? CategoryId { get; init; }
    public IReadOnlyList<SelectListItem> Categories { get; init; } = [];
    public IReadOnlyList<BookViewModel> Books { get; init; } = [];
    public bool IsFiltered => !string.IsNullOrWhiteSpace(Search) || CategoryId is not null;
}
