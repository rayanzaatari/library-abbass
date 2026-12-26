using LibrarySystem.Domain.Common;

namespace LibrarySystem.Domain.Entities;

public enum StockMovementType
{
    Added,
    Removed
}

public enum StockMovementReason
{
    OpeningStock,
    Purchased,
    Donated,
    Damaged,
    Lost
}

public class StockMovement
{
    public static readonly IReadOnlyList<StockMovementReason> AddReasons =
        [StockMovementReason.Purchased, StockMovementReason.Donated];

    public static readonly IReadOnlyList<StockMovementReason> RemoveReasons =
        [StockMovementReason.Damaged, StockMovementReason.Lost];

    private StockMovement() { }
    public StockMovement(int bookId, StockMovementType type, StockMovementReason reason, int quantity, DateTime nowUtc)
    {
        if(quantity <=0) throw new DomainException("Stock_QuantityMustBePositive");
        if(bookId <= 0) throw new DomainException("Stock_InvalidBookId");
        if(!IsAllowed(type, reason)) throw new DomainException("Stock_ReasonInvalid");

        BookId = bookId;              
        Type = type;
        Reason = reason;
        Quantity = quantity;
        CreatedAtUtc = nowUtc;
    }

    public int Id { get; private set; }
    public int BookId { get; private set; }
    public StockMovementType Type { get; private set; }
    public StockMovementReason Reason { get; private set; }
    public int Quantity { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Book? Book { get; private set; }

    private static bool IsAllowed(StockMovementType type, StockMovementReason reason) =>
        type == StockMovementType.Added
            ? reason == StockMovementReason.OpeningStock || AddReasons.Contains(reason)
            : RemoveReasons.Contains(reason);
}