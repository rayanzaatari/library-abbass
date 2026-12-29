using LibrarySystem.Domain.Entities;

namespace LibrarySystem.Application.Books;

public record StockMovementSummary(
    StockMovementType Type,
    StockMovementReason Reason,
    int Quantity,
    DateTime CreatedAtUtc);
