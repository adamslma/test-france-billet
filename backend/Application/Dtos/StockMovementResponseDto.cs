namespace StockManagement.Application.Dtos;

public sealed record StockMovementResponseDto(
    MovementTypeDto Type,
    int Quantity,
    DateTimeOffset OccurredAt);
