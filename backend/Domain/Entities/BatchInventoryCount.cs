using StockManagement.Domain.Exceptions;

namespace StockManagement.Domain.Entities;

public sealed record BatchInventoryCount
{
    public BatchInventoryCount(Guid batchId, int countedQuantity)
    {
        if (batchId == Guid.Empty)
        {
            throw new DomainException("A food batch identifier is required for inventory.");
        }

        if (countedQuantity < 0)
        {
            throw new DomainException("A food batch inventory quantity cannot be negative.");
        }

        BatchId = batchId;
        CountedQuantity = countedQuantity;
    }

    public Guid BatchId { get; }

    public int CountedQuantity { get; }
}
