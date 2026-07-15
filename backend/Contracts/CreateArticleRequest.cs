using StockManagement.Domain.Enums;

namespace StockManagement.Api.Contracts;

public enum ArticleKind
{
    Food,
    NonFood
}

public sealed record CreateArticleRequest(
    string Ean13,
    string Name,
    decimal PriceHt,
    ArticleKind? Type,
    DateOnly? ExpirationDate,
    ConsumptionType? ConsumptionType,
    PackagingLevel? PackagingLevel);
