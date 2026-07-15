using StockManagement.Domain.Enums;

namespace StockManagement.Application.Dtos;

public sealed record UpdateArticleDto(
    string Ean13,
    string Name,
    decimal PriceHt,
    ArticleKind? Type,
    DateOnly? ExpirationDate,
    ConsumptionType? ConsumptionType,
    PackagingLevel? PackagingLevel);
