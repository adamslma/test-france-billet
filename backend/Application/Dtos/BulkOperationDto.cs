namespace StockManagement.Application.Dtos;

public sealed record BulkOperationDto(
    string Ean13,
    int? Quantity = null,
    DateTime? ExpirationDate = null,
    IReadOnlyCollection<BatchInventoryCountDto>? CountedBatches = null);
