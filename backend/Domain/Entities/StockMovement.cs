using StockManagement.Domain.Enums;

namespace StockManagement.Domain.Entities;

public sealed class StockMovement
{
    internal StockMovement(MovementType type, int quantity, DateTimeOffset occurredAt)
    {
        Type = type;
        Quantity = quantity;
        OccurredAt = occurredAt;
    }

    public MovementType Type { get; }

    public int Quantity { get; }

    public DateTimeOffset OccurredAt { get; }
}
