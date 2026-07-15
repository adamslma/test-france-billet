using StockManagement.Application.Dtos;

namespace StockManagement.Api.Contracts;

public sealed record InventoryRequest(
    int? CountedQuantity,
    IReadOnlyCollection<BatchInventoryCountDto>? CountedBatches);
