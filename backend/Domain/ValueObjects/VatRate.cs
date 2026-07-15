using StockManagement.Domain.Exceptions;

namespace StockManagement.Domain.ValueObjects;

public sealed record VatRate
{
    public static VatRate Reduced { get; } = new(5.5m);
    public static VatRate Intermediate { get; } = new(10m);
    public static VatRate Standard { get; } = new(20m);

    public VatRate(decimal value)
    {
        if (value is not (5.5m or 10m or 20m))
        {
            throw new DomainException("A VAT rate must be 5.5%, 10%, or 20%.");
        }

        Value = value;
    }

    public decimal Value { get; }
}
