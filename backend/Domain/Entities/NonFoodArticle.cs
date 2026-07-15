using StockManagement.Domain.Enums;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Entities;

public sealed class NonFoodArticle : Article
{
    public NonFoodArticle(
        Ean13 ean13,
        string name,
        decimal priceHt,
        PackagingLevel packagingLevel)
        : base(ean13, name, priceHt)
    {
        UpdateDetails(name, priceHt, packagingLevel);
    }

    public PackagingLevel PackagingLevel { get; private set; }

    public void UpdateDetails(
        string name,
        decimal priceHt,
        PackagingLevel packagingLevel)
    {
        if (!Enum.IsDefined(packagingLevel))
        {
            throw new DomainException("The packaging level is invalid.");
        }

        UpdateCommonDetails(name, priceHt);
        PackagingLevel = packagingLevel;
    }

    public override int CalculateSellableStock()
    {
        return PackagingLevel == PackagingLevel.Unsalable
            ? 0
            : CalculateCurrentStock();
    }

    public override decimal CalculatePriceTtc() => ApplyVat(VatRate.Standard);
}
