using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Entities;

public sealed class FoodBatch
{
    private FoodBatch()
    {
    }

    internal FoodBatch(int quantity, ExpirationDate expirationDate)
    {
        if (quantity <= 0)
        {
            throw new DomainException("A food batch quantity must be greater than zero.");
        }

        Id = Guid.NewGuid();
        RemainingQuantity = quantity;
        ExpirationDate = expirationDate
            ?? throw new DomainException("A food batch expiration date is required.");
    }

    public Guid Id { get; private set; }

    public int RemainingQuantity { get; private set; }

    public ExpirationDate ExpirationDate { get; private set; } = null!;

    internal void Consume(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException("A consumed quantity must be greater than zero.");
        }

        if (quantity > RemainingQuantity)
        {
            throw new DomainException("A food batch cannot be consumed beyond its remaining quantity.");
        }

        RemainingQuantity -= quantity;
    }

    internal void ReconcileInventory(int countedQuantity)
    {
        if (countedQuantity < 0)
        {
            throw new DomainException("A food batch inventory quantity cannot be negative.");
        }

        RemainingQuantity = countedQuantity;
    }

    internal void ChangeExpirationDate(ExpirationDate newDate)
    {
        ExpirationDate = newDate
            ?? throw new DomainException("A food batch expiration date is required.");
    }

    public bool IsExpired(DateTime currentDate)
    {
        return ExpirationDate.IsExpired(currentDate);
    }
}
