using StockManagement.Domain.Exceptions;

namespace StockManagement.Domain.ValueObjects;

public sealed record Money
{
    private const decimal MaximumSupportedAmount = 9999999999999999.99m;

    public Money(decimal amount)
    {
        if (amount < 0m)
        {
            throw new DomainException("A monetary amount cannot be negative.");
        }

        if (amount > MaximumSupportedAmount)
        {
            throw new DomainException("The monetary amount exceeds the supported precision.");
        }

        if (decimal.Round(amount, 2, MidpointRounding.AwayFromZero) != amount)
        {
            throw new DomainException("A monetary amount cannot have more than two decimal places.");
        }

        Amount = amount;
    }

    public decimal Amount { get; }

    public Money AddVat(VatRate vatRate)
    {
        if (vatRate is null)
        {
            throw new DomainException("A VAT rate is required.");
        }

        var amountIncludingVat = Amount * (1m + vatRate.Value / 100m);

        return new Money(decimal.Round(
            amountIncludingVat,
            2,
            MidpointRounding.AwayFromZero));
    }
}
