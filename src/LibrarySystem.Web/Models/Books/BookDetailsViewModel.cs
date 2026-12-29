using LibrarySystem.Web.Models.Stock;

namespace LibrarySystem.Web.Models.Books;

public class BookDetailsViewModel
{
    public required BookViewModel Book { get; init; }
    public bool IsStaff { get; init; }
    public IReadOnlyList<StockMovementViewModel> Movements { get; init; } = [];
}
