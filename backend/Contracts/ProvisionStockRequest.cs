namespace StockManagement.Api.Contracts;

public sealed record ProvisionStockRequest(
    int Quantity,
    DateTime? ExpirationDate);
