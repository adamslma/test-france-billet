namespace StockManagement.Application.Dtos;

public sealed record UpdateArticleDto(
    string Ean13,
    string Name,
    decimal PriceHt,
    ArticleKind? Type,
    ConsumptionTypeDto? ConsumptionType,
    PackagingLevelDto? PackagingLevel);
