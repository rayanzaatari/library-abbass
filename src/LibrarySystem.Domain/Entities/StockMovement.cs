using LibrarySystem.Domain.Common;

namespace LibrarySystem.Domain.Entities;

public enum StockMovementType
{
    Added,
    Removed
}

public class StockMovement
{
    private StockMovement() { }
    public StockMovement(int bookId, StockMovementType type, int quantity, DateTime nowUtc)
    {
        if(quantity <=0) throw new DomainException("Stock_QuantityMustBePositive");
        if(bookId <= 0) throw new DomainException("Stock_InvalidBookId");


        BookId = bookId;              
        Type = type;
        Quantity = quantity;
        CreatedAtUtc = nowUtc;
    }

    public int Id { get; private set; }
    public int BookId { get; private set; }
    public StockMovementType Type { get; private set; }
    public int Quantity { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public Books? Books { get; private set; }
}