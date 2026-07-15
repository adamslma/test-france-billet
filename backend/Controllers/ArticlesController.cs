using Microsoft.AspNetCore.Mvc;
using StockManagement.Api.Contracts;
using StockManagement.Application.Dtos;
using StockManagement.Application.Services;

namespace StockManagement.Api.Controllers;

[ApiController]
[Route("api/articles")]
[Produces("application/json")]
public sealed class ArticlesController : ControllerBase
{
    private readonly ArticleService _articleService;

    public ArticlesController(ArticleService articleService)
    {
        _articleService = articleService
            ?? throw new ArgumentNullException(nameof(articleService));
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<ArticleResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ArticleResponseDto>>> GetAll()
    {
        var articles = await _articleService.GetAllArticlesAsync();

        return Ok(articles);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ArticleResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ArticleResponseDto>> Create(
        [FromBody] CreateArticleRequest request)
    {
        var article = request switch
        {
            { Type: ArticleKind.Food, ExpirationDate: { } expirationDate,
                ConsumptionType: { } consumptionType } =>
                await _articleService.AddFoodArticleAsync(
                new CreateFoodArticleDto(
                    request.Ean13,
                    request.Name,
                    request.PriceHt,
                    expirationDate,
                    consumptionType)),

            { Type: ArticleKind.NonFood, PackagingLevel: { } packagingLevel } =>
                await _articleService.AddNonFoodArticleAsync(
                new CreateNonFoodArticleDto(
                    request.Ean13,
                    request.Name,
                    request.PriceHt,
                    packagingLevel)),

            { Type: ArticleKind.Food } => throw new BadHttpRequestException(
                "A food article requires expirationDate and consumptionType."),

            { Type: ArticleKind.NonFood } => throw new BadHttpRequestException(
                "A non-food article requires packagingLevel."),

            _ => throw new BadHttpRequestException("The article type is not supported.")
        };

        return StatusCode(StatusCodes.Status201Created, article);
    }

    [HttpPost("{ean}/provision")]
    [ProducesResponseType(typeof(ArticleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticleResponseDto>> Provision(
        string ean,
        [FromBody] ProvisionStockRequest request)
    {
        var article = await _articleService.ProvisionStockAsync(
            new ProvisionStockDto(ean, request.Quantity));

        return Ok(article);
    }

    [HttpPost("{ean}/inventory")]
    [ProducesResponseType(typeof(ArticleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticleResponseDto>> Inventory(
        string ean,
        [FromBody] InventoryRequest request)
    {
        var article = await _articleService.PerformInventoryAsync(
            new InventoryDto(ean, request.CountedQuantity));

        return Ok(article);
    }
}
