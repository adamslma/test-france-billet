namespace StockManagement.Application.Dtos;

public sealed record InventoryDto(
    string Ean13,
    int? CountedQuantity,
    IReadOnlyCollection<BatchInventoryCountDto>? CountedBatches);
