using Microsoft.AspNetCore.Mvc;
using StockManagement.Api.Contracts;
using StockManagement.Application.Dtos;
using StockManagement.Application.Ports;

namespace StockManagement.Api.Controllers;

[ApiController]
[Route("api/articles")]
[Produces("application/json")]
public sealed class ArticlesController : ControllerBase
{
    private readonly IArticleService _articleService;

    public ArticlesController(IArticleService articleService)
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

    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ArticleResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<ArticleResponseDto>>> Search(
        [FromQuery] string? name,
        [FromQuery] string? ean,
        [FromQuery] string? articleType)
    {
        var articles = await _articleService.SearchArticlesAsync(name, ean, articleType);

        return Ok(articles);
    }

    [HttpGet("{ean}")]
    [ProducesResponseType(typeof(ArticleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticleResponseDto>> GetByEan(string ean)
    {
        var article = await _articleService.GetArticleByEanAsync(ean);

        return Ok(article);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ArticleResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ArticleResponseDto>> Create(
        [FromBody] CreateArticleRequest request)
    {
        var article = await _articleService.AddArticleAsync(
            new CreateArticleDto(
                Ean13: request.Ean13,
                Name: request.Name,
                PriceHt: request.PriceHt,
                Type: request.Type,
                InitialQuantity: request.InitialQuantity,
                InitialExpirationDate: request.InitialExpirationDate,
                ConsumptionType: request.ConsumptionType,
                PackagingLevel: request.PackagingLevel));

        return StatusCode(StatusCodes.Status201Created, article);
    }

    [HttpPut("{ean}")]
    [ProducesResponseType(typeof(ArticleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticleResponseDto>> Update(
        string ean,
        [FromBody] UpdateArticleRequest request)
    {
        var article = await _articleService.UpdateArticleAsync(
            new UpdateArticleDto(
                ean,
                request.Name,
                request.PriceHt,
                request.Type,
                request.ConsumptionType,
                request.PackagingLevel));

        return Ok(article);
    }

    [HttpDelete("{ean}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string ean)
    {
        await _articleService.DeleteArticleAsync(ean);

        return NoContent();
    }

    [HttpPost("bulk-provision")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ArticleResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyCollection<ArticleResponseDto>>> BulkProvision(
        [FromBody] IReadOnlyCollection<BulkOperationRequest> requests)
    {
        var articles = await _articleService.BulkProvisionAsync(
            requests
                .Select(request => new BulkOperationDto(
                    request.Ean13,
                    request.Quantity,
                    request.ExpirationDate,
                    request.CountedBatches))
                .ToArray());

        return Ok(articles);
    }

    [HttpPost("bulk-inventory")]
    [ProducesResponseType(typeof(IReadOnlyCollection<ArticleResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyCollection<ArticleResponseDto>>> BulkInventory(
        [FromBody] IReadOnlyCollection<BulkOperationRequest> requests)
    {
        var articles = await _articleService.BulkInventoryAsync(
            requests
                .Select(request => new BulkOperationDto(
                    request.Ean13,
                    request.Quantity,
                    request.ExpirationDate,
                    request.CountedBatches))
                .ToArray());

        return Ok(articles);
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
            new ProvisionStockDto(ean, request.Quantity, request.ExpirationDate));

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
            new InventoryDto(
                ean,
                request.CountedQuantity,
                request.CountedBatches));

        return Ok(article);
    }

    [HttpPost("{ean}/sale")]
    [ProducesResponseType(typeof(ArticleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticleResponseDto>> Sale(
        string ean,
        [FromBody] SaleStockRequest request)
    {
        var article = await _articleService.RecordSaleAsync(
            new SaleStockDto(ean, request.Quantity));

        return Ok(article);
    }

    [HttpPut("{ean}/batches/{batchId:guid}/dlc")]
    [ProducesResponseType(typeof(ArticleResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ArticleResponseDto>> UpdateBatchDlc(
        string ean,
        Guid batchId,
        [FromBody] UpdateBatchDlcRequest request)
    {
        var article = await _articleService.UpdateBatchDlcAsync(
            ean,
            batchId,
            new UpdateBatchDlcDto(request.NewExpirationDate));

        return Ok(article);
    }

    [HttpGet("{ean}/history")]
    [ProducesResponseType(
        typeof(IReadOnlyCollection<StockMovementResponseDto>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyCollection<StockMovementResponseDto>>> History(
        string ean)
    {
        var movements = await _articleService.GetHistoryAsync(ean);

        return Ok(movements);
    }
}
