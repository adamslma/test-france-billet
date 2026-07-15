using StockManagement.Application.Dtos;
using StockManagement.Application.Exceptions;
using StockManagement.Application.Ports;
using StockManagement.Domain.Entities;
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
                nameof(NonFoodArticle),
                null,
                null,
                nonFoodArticle.PackagingLevel),

            _ => throw new InvalidOperationException(
                $"Article type '{article.GetType().Name}' is not supported.")
        };
    }
}
