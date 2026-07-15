using StockManagement.Domain.Enums;

namespace StockManagement.Application.Dtos;

public sealed record CreateFoodArticleDto(
    string Ean13,
    string Name,
    decimal PriceHt,
    DateOnly ExpirationDate,
    ConsumptionType ConsumptionType);
