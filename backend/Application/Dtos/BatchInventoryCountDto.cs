namespace StockManagement.Application.Dtos;

public sealed record BatchInventoryCountDto(Guid BatchId, int CountedQuantity);
