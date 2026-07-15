using FluentAssertions;
using NSubstitute;
using StockManagement.Application.Dtos;
using StockManagement.Application.Ports;
using StockManagement.Application.Services;
using StockManagement.Domain.Entities;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Application.Tests;

public sealed class ArticleServiceTests
{
    [Fact]
    public async Task AddArticleAsync_WhenRequestIsValid_ShouldSaveCreatedArticle()
    {
        const string ean13 = "1234567890123";
        var repository = Substitute.For<IArticleRepository>();
        repository.GetByEanAsync(Arg.Any<Ean13>()).Returns((Article?)null);
        var service = new ArticleService(repository);
        var request = new CreateArticleDto(
            ean13,
            "Reusable bottle",
            12.50m,
            ArticleKind.NonFood,
            null,
            null,
            null,
            PackagingLevelDto.New);

        var result = await service.AddArticleAsync(request);

        result.Ean13.Should().Be(ean13);
        await repository.Received(1).SaveAsync(
            Arg.Is<Article>(article =>
                article.Ean13.Value == ean13 &&
                article.Name == request.Name));
    }
}
