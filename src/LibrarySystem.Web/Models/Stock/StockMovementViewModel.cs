using LibrarySystem.Application.Books;
using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Web.Models.Stock;

public class StockMovementViewModel
{
    public DateTime CreatedAt { get; init; }
    public string Change { get; init; } = string.Empty;
    public string ReasonKey { get; init; } = string.Empty;

    public static StockMovementViewModel From(StockMovementSummary movement) => new()
    {
        CreatedAt = movement.CreatedAtUtc.ToLocalTime(),
        Change = (movement.Type == StockMovementType.Added ? "+" : "-") + movement.Quantity,
        ReasonKey = $"StockReason_{movement.Reason}",
    };
}
