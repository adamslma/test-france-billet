namespace StockManagement.Application.Dtos;

public sealed record CreateArticleDto(
    string Ean13,
    string Name,
    decimal PriceHt,
    ArticleKind? Type,
    int? InitialQuantity,
    DateTime? InitialExpirationDate,
    ConsumptionTypeDto? ConsumptionType,
    PackagingLevelDto? PackagingLevel);
