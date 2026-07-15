using FluentAssertions;
using StockManagement.Domain.Entities;
using StockManagement.Domain.Enums;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Tests;

public sealed class FoodArticleTests
{
    [Fact]
    public void RecordSale_ShouldIgnoreExpiredBatchesAndConsumeFirstExpiringBatchFirst()
    {
        var today = DateTime.UtcNow.Date;
        var expiredDate = today.AddDays(-1);
        var nearExpirationDate = today.AddDays(2);
        var farExpirationDate = today.AddDays(10);
        var article = FoodArticle.Create(
            new Ean13("1234567890123"),
            "Fresh product",
            new Money(10m),
            ConsumptionType.Takeaway);

        article.AddProvisioning(5, new ExpirationDate(expiredDate));
        article.AddProvisioning(5, new ExpirationDate(nearExpirationDate));
        article.AddProvisioning(5, new ExpirationDate(farExpirationDate));

        article.RecordSale(5);

        article.Batches.Single(batch => batch.ExpirationDate.Value == expiredDate)
            .RemainingQuantity.Should().Be(5);
        article.Batches.Single(batch => batch.ExpirationDate.Value == nearExpirationDate)
            .RemainingQuantity.Should().Be(0);
        article.Batches.Single(batch => batch.ExpirationDate.Value == farExpirationDate)
            .RemainingQuantity.Should().Be(5);
    }
}
