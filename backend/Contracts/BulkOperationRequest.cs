namespace StockManagement.Api.Contracts;

public sealed record BulkOperationRequest(string Ean13, int Quantity);
