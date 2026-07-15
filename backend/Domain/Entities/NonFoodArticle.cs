using StockManagement.Domain.Enums;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Entities;

public sealed class NonFoodArticle : Article
{
    public NonFoodArticle(
        Ean13 ean13,
        string name,
        Money priceHt,
        PackagingLevel packagingLevel)
        : base(ean13, name, priceHt)
    {
        UpdateDetails(name, priceHt, packagingLevel);
    }

    public PackagingLevel PackagingLevel { get; private set; }

    public override ArticleType Type => ArticleType.NonFood;

    public override bool RequiresExpirationDate => false;

    public override void UpdateDetails(
        string name,
        Money priceHt,
        ArticleType? requestedType,
        ConsumptionType? consumptionType,
        PackagingLevel? packagingLevel)
    {
        if (requestedType != ArticleType.NonFood)
        {
            throw new DomainException("A non-food article cannot be updated as a food article.");
        }

        if (consumptionType.HasValue)
        {
            throw new DomainException("A non-food article cannot have a consumption type.");
        }

        if (!packagingLevel.HasValue)
        {
            throw new DomainException("A non-food article requires a packaging level.");
        }

        UpdateDetails(name, priceHt, packagingLevel.Value);
    }

    public void AddProvisioning(int quantity)
    {
        RecordProvisioning(quantity);
    }

    public override void Provision(int? quantity, ExpirationDate? expirationDate)
    {
        if (!quantity.HasValue)
        {
            throw new DomainException("A provisioning quantity is required.");
        }

        if (expirationDate is not null)
        {
            throw new DomainException(
                "A non-food article provisioning cannot have an expiration date.");
        }

        AddProvisioning(quantity.Value);
    }

    public void UpdateDetails(
        string name,
        Money priceHt,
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

    public override Money CalculatePriceTtc() => ApplyVat(VatRate.Standard);
}
