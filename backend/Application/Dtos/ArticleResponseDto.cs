using StockManagement.Domain.Enums;

namespace StockManagement.Application.Dtos;

public sealed record ArticleResponseDto(
    string Ean13,
    string Name,
    decimal PriceHt,
    decimal PriceTtc,
    int CurrentStock,
    string ArticleType,
    DateOnly? ExpirationDate,
    ConsumptionType? ConsumptionType,
    PackagingLevel? PackagingLevel);
