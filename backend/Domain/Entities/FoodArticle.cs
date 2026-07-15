using StockManagement.Domain.Enums;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Entities;

public sealed class FoodArticle : Article
{
    private readonly List<FoodBatch> _batches = [];
    private readonly IReadOnlyCollection<FoodBatch> _batchesView;

    public FoodArticle(
        Ean13 ean13,
        string name,
        Money priceHt,
        ConsumptionType consumptionType)
        : base(ean13, name, priceHt)
    {
        _batchesView = _batches.AsReadOnly();
        UpdateDetails(name, priceHt, consumptionType);
    }

    public static FoodArticle Create(
        Ean13 ean13,
        string name,
        Money priceHt,
        ConsumptionType consumptionType,
        int? initialQuantity = null,
        ExpirationDate? initialExpirationDate = null)
    {
        var article = new FoodArticle(ean13, name, priceHt, consumptionType);

        switch (initialQuantity, initialExpirationDate)
        {
            case ({ } quantity, { } expirationDate):
                article.AddProvisioning(quantity, expirationDate);
                break;

            case (null, null):
                break;

            default:
                throw new DomainException(
                    "An initial food batch requires initialQuantity and initialExpirationDate.");
        }

        return article;
    }

    public IReadOnlyCollection<FoodBatch> Batches => _batchesView;

    public ConsumptionType ConsumptionType { get; private set; }

    public override ArticleType Type => ArticleType.Food;

    public override bool RequiresExpirationDate => true;

    public override void UpdateDetails(
        string name,
        Money priceHt,
        ArticleType? requestedType,
        ConsumptionType? consumptionType,
        PackagingLevel? packagingLevel)
    {
        if (requestedType != ArticleType.Food)
        {
            throw new DomainException("A food article cannot be updated as a non-food article.");
        }

        if (!consumptionType.HasValue)
        {
            throw new DomainException("A food article requires a consumption type.");
        }

        if (packagingLevel.HasValue)
        {
            throw new DomainException("A food article cannot have a packaging level.");
        }

        UpdateDetails(name, priceHt, consumptionType.Value);
    }

    public void UpdateDetails(
        string name,
        Money priceHt,
        ConsumptionType consumptionType)
    {
        if (!Enum.IsDefined(consumptionType))
        {
            throw new DomainException("The consumption type is invalid.");
        }

        UpdateCommonDetails(name, priceHt);
        ConsumptionType = consumptionType;
    }

    public void AddProvisioning(int quantity, ExpirationDate expirationDate)
    {
        var batch = new FoodBatch(quantity, expirationDate);

        if (quantity > int.MaxValue - CalculateBatchStock())
        {
            throw new DomainException(
                "The provisioning would exceed the maximum supported food stock.");
        }

        RecordProvisioning(quantity);
        _batches.Add(batch);
    }

    public override void Provision(int? quantity, ExpirationDate? expirationDate)
    {
        if (!quantity.HasValue)
        {
            throw new DomainException("A provisioning quantity is required.");
        }

        if (expirationDate is null)
        {
            throw new DomainException(
                "A food article provisioning requires an expiration date.");
        }

        AddProvisioning(quantity.Value, expirationDate);
    }

    public override void UpdateBatchExpirationDate(
        Guid batchId,
        ExpirationDate newExpirationDate)
    {
        var batch = _batches.FirstOrDefault(candidate => candidate.Id == batchId)
            ?? throw new DomainException("The food batch does not exist for this article.");

        batch.ChangeExpirationDate(newExpirationDate);
    }

    public override void PerformInventory(int countedQuantity)
    {
        throw new DomainException(
            "A food article inventory requires a count for every food batch.");
    }

    public void PerformInventory(IEnumerable<BatchInventoryCount> countedBatches)
    {
        if (countedBatches is null)
        {
            throw new DomainException("Food batch inventory counts are required.");
        }

        var counts = countedBatches.ToArray();
        if (counts.Any(count => count is null))
        {
            throw new DomainException("A food batch inventory count cannot be null.");
        }

        var duplicatedBatchId = counts
            .GroupBy(count => count.BatchId)
            .FirstOrDefault(group => group.Count() > 1)
            ?.Key;

        if (duplicatedBatchId.HasValue)
        {
            throw new DomainException(
                $"Food batch '{duplicatedBatchId}' was counted more than once.");
        }

        var countsByBatchId = counts.ToDictionary(
            count => count.BatchId,
            count => count.CountedQuantity);

        var unknownBatchId = countsByBatchId.Keys
            .FirstOrDefault(batchId => _batches.All(batch => batch.Id != batchId));

        if (unknownBatchId != Guid.Empty)
        {
            throw new DomainException(
                $"Food batch '{unknownBatchId}' does not exist for this article.");
        }

        var missingBatch = _batches
            .FirstOrDefault(batch => !countsByBatchId.ContainsKey(batch.Id));

        if (missingBatch is not null)
        {
            throw new DomainException(
                $"Food batch '{missingBatch.Id}' must be included in the inventory.");
        }

        var countedStock = counts.Sum(count => (long)count.CountedQuantity);
        if (countedStock > int.MaxValue)
        {
            throw new DomainException("The counted food stock exceeds the supported maximum.");
        }

        foreach (var batch in _batches)
        {
            batch.ReconcileInventory(countsByBatchId[batch.Id]);
        }

        AddMovement(MovementType.InventoryAdjustment, (int)countedStock);
    }

    public override void PerformInventory(
        int? countedQuantity,
        IEnumerable<BatchInventoryCount>? countedBatches)
    {
        if (countedQuantity.HasValue)
        {
            throw new DomainException(
                "A food article inventory cannot use a global counted quantity.");
        }

        if (countedBatches is null)
        {
            throw new DomainException(
                "A food article inventory requires a count for every food batch.");
        }

        PerformInventory(countedBatches);
    }

    public override void RecordSale(int quantity)
    {
        EnsureStrictlyPositive(quantity, "A sale quantity must be greater than zero.");

        var currentDate = DateTime.UtcNow;
        var sellableBatches = _batches
            .Where(batch => batch.RemainingQuantity > 0 && !batch.IsExpired(currentDate))
            .OrderBy(batch => batch.ExpirationDate.Value)
            .ToArray();

        var sellableStock = sellableBatches.Sum(batch => (long)batch.RemainingQuantity);
        if (quantity > sellableStock)
        {
            throw new DomainException("A sale cannot exceed the sellable stock.");
        }

        var remainingQuantityToConsume = quantity;

        foreach (var batch in sellableBatches)
        {
            var consumedQuantity = Math.Min(
                batch.RemainingQuantity,
                remainingQuantityToConsume);

            batch.Consume(consumedQuantity);
            remainingQuantityToConsume -= consumedQuantity;

            if (remainingQuantityToConsume == 0)
            {
                break;
            }
        }

        AddMovement(MovementType.Sale, quantity);
    }

    public override int CalculateSellableStock()
    {
        var currentDate = DateTime.UtcNow;
        var sellableStock = _batches
            .Where(batch => batch.RemainingQuantity > 0 && !batch.IsExpired(currentDate))
            .Sum(batch => (long)batch.RemainingQuantity);

        if (sellableStock > int.MaxValue)
        {
            throw new DomainException("The sellable food stock exceeds the supported maximum.");
        }

        return (int)sellableStock;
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

    private int CalculateBatchStock()
    {
        var batchStock = _batches.Sum(batch => (long)batch.RemainingQuantity);

        if (batchStock > int.MaxValue)
        {
            throw new DomainException("The food stock exceeds the supported maximum.");
        }

        return (int)batchStock;
    }
}
