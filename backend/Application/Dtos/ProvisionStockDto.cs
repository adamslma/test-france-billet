namespace StockManagement.Application.Dtos;

public sealed record ProvisionStockDto(
    string Ean13,
    int Quantity,
    DateTime? ExpirationDate);
