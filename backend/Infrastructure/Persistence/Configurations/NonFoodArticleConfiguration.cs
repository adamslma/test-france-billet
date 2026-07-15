using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockManagement.Domain.Entities;

namespace StockManagement.Infrastructure.Persistence.Configurations;

internal sealed class NonFoodArticleConfiguration : IEntityTypeConfiguration<NonFoodArticle>
{
    public void Configure(EntityTypeBuilder<NonFoodArticle> builder)
    {
        builder.Property(article => article.PackagingLevel)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();
    }
}
