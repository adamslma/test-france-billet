namespace StockManagement.Application.Dtos;

public sealed record ArticleResponseDto(
    string Ean13,
    string Name,
    decimal PriceHt,
    decimal PriceTtc,
    int CurrentStock,
    int SellableStock,
    bool CanBeSold,
    int MaximumSaleQuantity,
    bool RequiresExpirationDate,
    string ArticleType,
    IReadOnlyCollection<FoodBatchResponseDto>? Batches,
    ConsumptionTypeDto? ConsumptionType,
    PackagingLevelDto? PackagingLevel);
