using StockManagement.Domain.Enums;

namespace StockManagement.Application.Dtos;

public sealed record StockMovementResponseDto(
    MovementType Type,
    int Quantity,
    DateTimeOffset OccurredAt);
