using StockManagement.Application.Dtos;

namespace StockManagement.Api.Contracts;

public sealed record CreateArticleRequest(
    string Ean13,
    string Name,
    decimal PriceHt,
    ArticleKind? Type,
    int? InitialQuantity,
    DateTime? InitialExpirationDate,
    ConsumptionTypeDto? ConsumptionType,
    PackagingLevelDto? PackagingLevel);
