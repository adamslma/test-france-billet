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

    public async Task<ArticleResponseDto> AddArticleAsync(CreateArticleDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var ean = new Ean13(request.Ean13);
        var priceHt = new Money(request.PriceHt);
        var article = CreateArticle(ean, priceHt, request);

        await EnsureArticleDoesNotExistAsync(ean);
        await _articleRepository.SaveAsync(article);

        return ToResponseDto(article);
    }

    public async Task<ArticleResponseDto> UpdateArticleAsync(UpdateArticleDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        var priceHt = new Money(request.PriceHt);
        UpdateArticleDetails(article, priceHt, request);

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

    public async Task<ArticleResponseDto> RecordSaleAsync(SaleStockDto request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var article = await GetRequiredArticleAsync(new Ean13(request.Ean13));
        article.RecordSale(request.Quantity);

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

    private static Article CreateArticle(
        Ean13 ean,
        Money priceHt,
        CreateArticleDto request)
    {
        return request switch
        {
            {
                Type: ArticleKind.Food,
                ExpirationDate: { } expirationDate,
                ConsumptionType: { } consumptionType
            } => new FoodArticle(
                ean,
                request.Name,
                priceHt,
                expirationDate,
                consumptionType),

            {
                Type: ArticleKind.NonFood,
                PackagingLevel: { } packagingLevel
            } => new NonFoodArticle(
                ean,
                request.Name,
                priceHt,
                packagingLevel),

            { Type: ArticleKind.Food } => throw new DomainException(
                "A food article requires expirationDate and consumptionType."),

            { Type: ArticleKind.NonFood } => throw new DomainException(
                "A non-food article requires packagingLevel."),

            _ => throw new DomainException("The article type is not supported.")
        };
    }

    private static void UpdateArticleDetails(
        Article article,
        Money priceHt,
        UpdateArticleDto request)
    {
        switch (request)
        {
            case
            {
                Type: ArticleKind.Food,
                ExpirationDate: { } expirationDate,
                ConsumptionType: { } consumptionType
            } when article is FoodArticle foodArticle:
                foodArticle.UpdateDetails(
                    request.Name,
                    priceHt,
                    expirationDate,
                    consumptionType);
                return;

            case
            {
                Type: ArticleKind.NonFood,
                PackagingLevel: { } packagingLevel
            } when article is NonFoodArticle nonFoodArticle:
                nonFoodArticle.UpdateDetails(
                    request.Name,
                    priceHt,
                    packagingLevel);
                return;

            case { Type: ArticleKind.Food, ExpirationDate: null }:
            case { Type: ArticleKind.Food, ConsumptionType: null }:
                throw new DomainException(
                    "A food article requires expirationDate and consumptionType.");

            case { Type: ArticleKind.NonFood, PackagingLevel: null }:
                throw new DomainException(
                    "A non-food article requires packagingLevel.");

            case { Type: ArticleKind.Food }:
                throw new DomainException(
                    "A non-food article cannot be updated as a food article.");

            case { Type: ArticleKind.NonFood }:
                throw new DomainException(
                    "A food article cannot be updated as a non-food article.");

            default:
                throw new DomainException("The article type is not supported.");
        }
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
                foodArticle.PriceHt.Amount,
                foodArticle.CalculatePriceTtc().Amount,
                foodArticle.CalculateCurrentStock(),
                foodArticle.CalculateSellableStock(),
                nameof(FoodArticle),
                foodArticle.ExpirationDate,
                foodArticle.ConsumptionType,
                null),

            NonFoodArticle nonFoodArticle => new ArticleResponseDto(
                nonFoodArticle.Ean13.Value,
                nonFoodArticle.Name,
                nonFoodArticle.PriceHt.Amount,
                nonFoodArticle.CalculatePriceTtc().Amount,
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
