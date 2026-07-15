using StockManagement.Domain.Enums;

namespace StockManagement.Application.Dtos;

public sealed record CreateNonFoodArticleDto(
    string Ean13,
    string Name,
    decimal PriceHt,
    PackagingLevel PackagingLevel);
