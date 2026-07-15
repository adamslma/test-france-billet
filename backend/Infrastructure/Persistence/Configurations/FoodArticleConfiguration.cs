using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockManagement.Domain.Entities;

namespace StockManagement.Infrastructure.Persistence.Configurations;

internal sealed class FoodArticleConfiguration : IEntityTypeConfiguration<FoodArticle>
{
    public void Configure(EntityTypeBuilder<FoodArticle> builder)
    {
        builder.Property(article => article.ExpirationDate)
            .IsRequired();

        builder.Property(article => article.ConsumptionType)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();
    }
}
