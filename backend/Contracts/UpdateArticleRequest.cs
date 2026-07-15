using StockManagement.Application.Dtos;
using StockManagement.Domain.Enums;

namespace StockManagement.Api.Contracts;

public sealed record UpdateArticleRequest(
    string Name,
    decimal PriceHt,
    ArticleKind? Type,
    DateOnly? ExpirationDate,
    ConsumptionType? ConsumptionType,
    PackagingLevel? PackagingLevel);
