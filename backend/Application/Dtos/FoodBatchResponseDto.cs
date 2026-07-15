namespace StockManagement.Application.Dtos;

public sealed record FoodBatchResponseDto(
    Guid Id,
    int RemainingQuantity,
    DateTime ExpirationDate,
    bool IsExpired);
