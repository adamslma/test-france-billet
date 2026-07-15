using StockManagement.Domain.Enums;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Entities;

public sealed class FoodArticle : Article
{
    public FoodArticle(
        Ean13 ean13,
        string name,
        Money priceHt,
        DateOnly expirationDate,
        ConsumptionType consumptionType)
        : base(ean13, name, priceHt)
    {
        UpdateDetails(name, priceHt, expirationDate, consumptionType);
    }

    public DateOnly ExpirationDate { get; private set; }

    public ConsumptionType ConsumptionType { get; private set; }

    public void UpdateDetails(
        string name,
        Money priceHt,
        DateOnly expirationDate,
        ConsumptionType consumptionType)
    {
        if (!Enum.IsDefined(consumptionType))
        {
            throw new DomainException("The consumption type is invalid.");
        }

        UpdateCommonDetails(name, priceHt);
        ExpirationDate = expirationDate;
        ConsumptionType = consumptionType;
    }

    public override int CalculateSellableStock()
    {
        var todayUtc = DateOnly.FromDateTime(DateTime.UtcNow);

        return ExpirationDate < todayUtc ? 0 : CalculateCurrentStock();
    }

    public override Money CalculatePriceTtc()
    {
        var vatRate = ConsumptionType switch
        {
            ConsumptionType.Takeaway => VatRate.Reduced,
            ConsumptionType.DineIn => VatRate.Intermediate,
            ConsumptionType.Both => VatRate.Intermediate,
            _ => throw new DomainException("The consumption type is invalid.")
        };

        return ApplyVat(vatRate);
    }
}
