using StockManagement.Application.Dtos;

namespace StockManagement.Api.Contracts;

public sealed record BulkOperationRequest(
    string Ean13,
    int? Quantity = null,
    DateTime? ExpirationDate = null,
    IReadOnlyCollection<BatchInventoryCountDto>? CountedBatches = null);
