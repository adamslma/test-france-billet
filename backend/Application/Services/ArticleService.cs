using StockManagement.Application.Dtos;
using StockManagement.Application.Exceptions;
using StockManagement.Application.Ports;
using StockManagement.Domain.Entities;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Application.Services;

public sealed class ArticleService
{
    private readonly IArticleRepository _articleRepository;

    public ArticleService(IArticleRepository articleRepository)
    {
        _articleRepository = articleRepository
            ?? throw new ArgumentNullException(nameof(articleRepository));
    }

    public async Task<ArticleResponseDto> AddFoodArticleAsync(CreateFoodArticleDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ean = new Ean13(request.Ean13);
        await EnsureArticleDoesNotExistAsync(ean);

        var article = new FoodArticle(
            ean,
            request.Name,
            request.PriceHt,
            request.ExpirationDate,
            request.ConsumptionType);

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<ArticleResponseDto> AddNonFoodArticleAsync(CreateNonFoodArticleDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ean = new Ean13(request.Ean13);
        await EnsureArticleDoesNotExistAsync(ean);

        var article = new NonFoodArticle(
            ean,
            request.Name,
            request.PriceHt,
            request.PackagingLevel);

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<ArticleResponseDto> UpdateFoodArticleAsync(UpdateFoodArticleDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        if (article is not FoodArticle foodArticle)
        {
            throw new DomainException("A non-food article cannot be updated as a food article.");
        }

        foodArticle.UpdateDetails(
            request.Name,
            request.PriceHt,
            request.ExpirationDate,
            request.ConsumptionType);

        await _articleRepository.SaveAsync(foodArticle);

        return ToResponseDto(foodArticle);
    }

    public async Task<ArticleResponseDto> UpdateNonFoodArticleAsync(
        UpdateNonFoodArticleDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        if (article is not NonFoodArticle nonFoodArticle)
        {
            throw new DomainException("A food article cannot be updated as a non-food article.");
        }

        nonFoodArticle.UpdateDetails(
            request.Name,
            request.PriceHt,
            request.PackagingLevel);

        await _articleRepository.SaveAsync(nonFoodArticle);

        return ToResponseDto(nonFoodArticle);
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
        article.AddProvisioning(request.Quantity);

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<ArticleResponseDto> PerformInventoryAsync(InventoryDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        article.PerformInventory(request.CountedQuantity);

        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<IReadOnlyCollection<ArticleResponseDto>> BulkProvisionAsync(
        IReadOnlyCollection<BulkOperationDto> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);

        return await ApplyBulkOperationAsync(
            operations,
            static (article, quantity) => article.AddProvisioning(quantity));
    }

    public async Task<IReadOnlyCollection<ArticleResponseDto>> BulkInventoryAsync(
        IReadOnlyCollection<BulkOperationDto> operations)
    {
        ArgumentNullException.ThrowIfNull(operations);

        return await ApplyBulkOperationAsync(
            operations,
            static (article, quantity) => article.PerformInventory(quantity));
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
                movement.Type,
                movement.Quantity,
                movement.OccurredAt))
            .ToArray();
    }

    private async Task<IReadOnlyCollection<ArticleResponseDto>> ApplyBulkOperationAsync(
        IReadOnlyCollection<BulkOperationDto> operations,
        Action<Article, int> applyOperation)
    {
        var changedArticles = new List<Article>(operations.Count);

        foreach (var operation in operations)
        {
            var article = await GetRequiredArticleAsync(new Ean13(operation.Ean13));
            applyOperation(article, operation.Quantity);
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
        return article switch
        {
            FoodArticle foodArticle => new ArticleResponseDto(
                foodArticle.Ean13.Value,
                foodArticle.Name,
                foodArticle.PriceHt,
                foodArticle.CalculatePriceTtc(),
                foodArticle.CalculateCurrentStock(),
                foodArticle.CalculateSellableStock(),
                nameof(FoodArticle),
                foodArticle.ExpirationDate,
                foodArticle.ConsumptionType,
                null),

            NonFoodArticle nonFoodArticle => new ArticleResponseDto(
                nonFoodArticle.Ean13.Value,
                nonFoodArticle.Name,
                nonFoodArticle.PriceHt,
                nonFoodArticle.CalculatePriceTtc(),
                nonFoodArticle.CalculateCurrentStock(),
                nonFoodArticle.CalculateSellableStock(),
                nameof(NonFoodArticle),
                null,
                null,
                nonFoodArticle.PackagingLevel),

            _ => throw new InvalidOperationException(
                $"Article type '{article.GetType().Name}' is not supported.")
        };
    }
}
