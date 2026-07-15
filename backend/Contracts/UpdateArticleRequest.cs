using StockManagement.Application.Dtos;

namespace StockManagement.Api.Contracts;

public sealed record UpdateArticleRequest(
    string Name,
    decimal PriceHt,
    ArticleKind? Type,
    ConsumptionTypeDto? ConsumptionType,
    PackagingLevelDto? PackagingLevel);
