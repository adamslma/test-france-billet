using StockManagement.Domain.Enums;

namespace StockManagement.Application.Dtos;

public sealed record UpdateNonFoodArticleDto(
    string Ean13,
    string Name,
    decimal PriceHt,
    PackagingLevel PackagingLevel);
