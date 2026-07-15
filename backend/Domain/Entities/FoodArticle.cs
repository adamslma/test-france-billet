using StockManagement.Domain.Enums;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Entities;

public sealed class FoodArticle : Article
{
    public FoodArticle(
        Ean13 ean13,
        string name,
        decimal priceHt,
        DateOnly expirationDate,
        ConsumptionType consumptionType)
        : base(ean13, name, priceHt)
    {
        if (!Enum.IsDefined(consumptionType))
        {
            throw new DomainException("The consumption type is invalid.");
        }

        ExpirationDate = expirationDate;
        ConsumptionType = consumptionType;
    }

    public DateOnly ExpirationDate { get; }

    public ConsumptionType ConsumptionType { get; }

    public override decimal CalculatePriceTtc()
    {
        var vatRate = ConsumptionType switch
        {
            ConsumptionType.Takeaway => VatRate.Reduced,
            ConsumptionType.DineIn => VatRate.Intermediate,
            _ => throw new DomainException("The consumption type is invalid.")
        };

        return ApplyVat(vatRate);
    }
}
