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
        if (!Enum.IsDefined(packagingLevel))
        {
            throw new DomainException("The packaging level is invalid.");
        }

        PackagingLevel = packagingLevel;
    }

    public PackagingLevel PackagingLevel { get; }

    public override decimal CalculatePriceTtc() => ApplyVat(VatRate.Standard);
}
