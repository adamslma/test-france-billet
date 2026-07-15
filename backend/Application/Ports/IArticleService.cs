using StockManagement.Application.Dtos;

namespace StockManagement.Application.Ports;

public interface IArticleService
{
    Task<ArticleResponseDto> AddArticleAsync(CreateArticleDto request);

    Task<ArticleResponseDto> UpdateArticleAsync(UpdateArticleDto request);

    Task DeleteArticleAsync(string ean13);

    Task<ArticleResponseDto> ProvisionStockAsync(ProvisionStockDto request);

    Task<ArticleResponseDto> PerformInventoryAsync(InventoryDto request);

    Task<ArticleResponseDto> RecordSaleAsync(SaleStockDto request);

    Task<ArticleResponseDto> UpdateBatchDlcAsync(
        string ean13,
        Guid batchId,
        UpdateBatchDlcDto request);

    Task<IReadOnlyCollection<ArticleResponseDto>> BulkProvisionAsync(
        IReadOnlyCollection<BulkOperationDto> operations);

    Task<IReadOnlyCollection<ArticleResponseDto>> BulkInventoryAsync(
        IReadOnlyCollection<BulkOperationDto> operations);

    Task<ArticleResponseDto> GetArticleByEanAsync(string ean13);

    Task<IReadOnlyCollection<ArticleResponseDto>> GetAllArticlesAsync();

    Task<IReadOnlyCollection<ArticleResponseDto>> SearchArticlesAsync(
        string? name,
        string? ean,
        string? articleType);

    Task<IReadOnlyCollection<StockMovementResponseDto>> GetHistoryAsync(string ean13);
}
