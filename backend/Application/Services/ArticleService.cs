using StockManagement.Application.Dtos;
using StockManagement.Application.Exceptions;
using StockManagement.Application.Ports;
using StockManagement.Domain.Entities;
using StockManagement.Domain.Enums;
using StockManagement.Domain.Factories;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Application.Services;

public sealed class ArticleService : IArticleService
{
    private readonly IArticleRepository _articleRepository;

    public ArticleService(IArticleRepository articleRepository)
    {
        _articleRepository = articleRepository
            ?? throw new ArgumentNullException(nameof(articleRepository));
    }

    public async Task<ArticleResponseDto> AddArticleAsync(CreateArticleDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ean = new Ean13(request.Ean13);
        var priceHt = new Money(request.PriceHt);
        var article = ArticleFactory.Create(
            ToDomain(request.Type),
            ean,
            request.Name,
            priceHt,
            request.InitialQuantity,
            ToDomainExpirationDate(request.InitialExpirationDate),
            ToDomain(request.ConsumptionType),
            ToDomain(request.PackagingLevel));

        await EnsureArticleDoesNotExistAsync(ean);
        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<ArticleResponseDto> UpdateArticleAsync(UpdateArticleDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        var priceHt = new Money(request.PriceHt);
        article.UpdateDetails(
            request.Name,
            priceHt,
            ToDomain(request.Type),
            ToDomain(request.ConsumptionType),
            ToDomain(request.PackagingLevel));

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task DeleteArticleAsync(string ean13)
    {
        var article = await GetRequiredArticleAsync(new Ean13(ean13));

        await _articleRepository.DeleteAsync(article);
    }

    public async Task<ArticleResponseDto> ProvisionStockAsync(ProvisionStockDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        article.Provision(
            request.Quantity,
            ToDomainExpirationDate(request.ExpirationDate));

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<ArticleResponseDto> PerformInventoryAsync(InventoryDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        article.PerformInventory(
            request.CountedQuantity,
            ToDomain(request.CountedBatches));

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<ArticleResponseDto> RecordSaleAsync(SaleStockDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        article.RecordSale(request.Quantity);

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<ArticleResponseDto> UpdateBatchDlcAsync(
        string ean13,
        Guid batchId,
        UpdateBatchDlcDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(ean13));

        article.UpdateBatchExpirationDate(
            batchId,
            new ExpirationDate(request.NewExpirationDate));

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<IReadOnlyCollection<ArticleResponseDto>> BulkProvisionAsync(
        IReadOnlyCollection<BulkOperationDto> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);

        return await ApplyBulkOperationAsync(
            operations,
            static (article, operation) => article.Provision(
                operation.Quantity,
                ToDomainExpirationDate(operation.ExpirationDate)));
    }

    public async Task<IReadOnlyCollection<ArticleResponseDto>> BulkInventoryAsync(
        IReadOnlyCollection<BulkOperationDto> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);

        return await ApplyBulkOperationAsync(
            operations,
            static (article, operation) => article.PerformInventory(
                operation.Quantity,
                ToDomain(operation.CountedBatches)));
    }

    public async Task<ArticleResponseDto> GetArticleByEanAsync(string ean13)
    {
        var article = await GetRequiredArticleAsync(new Ean13(ean13));

        return ToResponseDto(article);
    }

    public async Task<IReadOnlyCollection<ArticleResponseDto>> GetAllArticlesAsync()
    {
        var articles = await _articleRepository.GetAllAsync();

        return articles.Select(ToResponseDto).ToArray();
    }

    public async Task<IReadOnlyCollection<ArticleResponseDto>> SearchArticlesAsync(
        string? name,
        string? ean,
        string? articleType)
    {
        var articles = await _articleRepository.GetAllAsync();

        return articles
            .Where(article => Matches(article.Name, name))
            .Where(article => Matches(article.Ean13.Value, ean))
            .Where(article =>
                string.IsNullOrWhiteSpace(articleType)
                || string.Equals(
                    article.GetType().Name,
                    articleType.Trim(),
                    StringComparison.OrdinalIgnoreCase))
            .Select(ToResponseDto)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<StockMovementResponseDto>> GetHistoryAsync(
        string ean13)
    {
        var article = await GetRequiredArticleAsync(new Ean13(ean13));

        return article.StockMovements
            .OrderByDescending(movement => movement.OccurredAt)
            .Select(movement => new StockMovementResponseDto(
                (MovementTypeDto)(int)movement.Type,
                movement.Quantity,
                movement.OccurredAt))
            .ToArray();
    }

    private async Task<IReadOnlyCollection<ArticleResponseDto>> ApplyBulkOperationAsync(
        IReadOnlyCollection<BulkOperationDto> operations,
        Action<Article, BulkOperationDto> applyOperation)
    {
        var changedArticles = new List<Article>(operations.Count);

        foreach (var operation in operations)
        {
            var article = await GetRequiredArticleAsync(new Ean13(operation.Ean13));
            applyOperation(article, operation);
            changedArticles.Add(article);
        }

        await _articleRepository.SaveAllAsync(
            changedArticles.DistinctBy(article => article.Ean13).ToArray());

        return changedArticles.Select(ToResponseDto).ToArray();
    }

    private async Task EnsureArticleDoesNotExistAsync(Ean13 ean)
    {
        if (await _articleRepository.GetByEanAsync(ean) is not null)
        {
            throw new ArticleAlreadyExistsException(ean);
        }
    }

    private async Task<Article> GetRequiredArticleAsync(Ean13 ean)
    {
        return await _articleRepository.GetByEanAsync(ean)
            ?? throw new ArticleNotFoundException(ean);
    }

    private static bool Matches(string value, string? criterion)
    {
        return string.IsNullOrWhiteSpace(criterion)
            || value.Contains(criterion.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    private static ArticleResponseDto ToResponseDto(Article article)
    {
        var currentDate = DateTime.UtcNow;

        return article switch
        {
            FoodArticle foodArticle => new ArticleResponseDto(
                foodArticle.Ean13.Value,
                foodArticle.Name,
                foodArticle.PriceHt.Amount,
                foodArticle.CalculatePriceTtc().Amount,
                foodArticle.CalculateCurrentStock(),
                foodArticle.CalculateSellableStock(),
                foodArticle.CanBeSold,
                foodArticle.MaximumSaleQuantity,
                foodArticle.RequiresExpirationDate,
                nameof(FoodArticle),
                foodArticle.Batches
                    .OrderBy(batch => batch.ExpirationDate.Value)
                    .Select(batch => new FoodBatchResponseDto(
                        batch.Id,
                        batch.RemainingQuantity,
                        batch.ExpirationDate.Value,
                        batch.IsExpired(currentDate)))
                    .ToArray(),
                ToDto(foodArticle.ConsumptionType),
                null),

            NonFoodArticle nonFoodArticle => new ArticleResponseDto(
                nonFoodArticle.Ean13.Value,
                nonFoodArticle.Name,
                nonFoodArticle.PriceHt.Amount,
                nonFoodArticle.CalculatePriceTtc().Amount,
                nonFoodArticle.CalculateCurrentStock(),
                nonFoodArticle.CalculateSellableStock(),
                nonFoodArticle.CanBeSold,
                nonFoodArticle.MaximumSaleQuantity,
                nonFoodArticle.RequiresExpirationDate,
                nameof(NonFoodArticle),
                null,
                null,
                ToDto(nonFoodArticle.PackagingLevel)),

            _ => throw new InvalidOperationException(
                $"Article type '{article.GetType().Name}' is not supported.")
        };
    }

    private static ArticleType? ToDomain(ArticleKind? type) =>
        type.HasValue ? (ArticleType)(int)type.Value : null;

    private static ConsumptionType? ToDomain(ConsumptionTypeDto? consumptionType) =>
        consumptionType.HasValue
            ? (ConsumptionType)(int)consumptionType.Value
            : null;

    private static PackagingLevel? ToDomain(PackagingLevelDto? packagingLevel) =>
        packagingLevel.HasValue
            ? (PackagingLevel)(int)packagingLevel.Value
            : null;

    private static ExpirationDate? ToDomainExpirationDate(DateTime? expirationDate) =>
        expirationDate.HasValue ? new ExpirationDate(expirationDate.Value) : null;

    private static IReadOnlyCollection<BatchInventoryCount>? ToDomain(
        IReadOnlyCollection<BatchInventoryCountDto>? countedBatches) =>
        countedBatches?.Select(count => new BatchInventoryCount(
            count.BatchId,
            count.CountedQuantity)).ToArray();

    private static ConsumptionTypeDto ToDto(ConsumptionType consumptionType) =>
        (ConsumptionTypeDto)(int)consumptionType;

    private static PackagingLevelDto ToDto(PackagingLevel packagingLevel) =>
        (PackagingLevelDto)(int)packagingLevel;
}
