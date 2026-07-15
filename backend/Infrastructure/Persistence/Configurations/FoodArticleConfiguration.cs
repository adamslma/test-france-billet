using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockManagement.Domain.Entities;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Infrastructure.Persistence.Configurations;

internal sealed class FoodArticleConfiguration : IEntityTypeConfiguration<FoodArticle>
{
    public void Configure(EntityTypeBuilder<FoodArticle> builder)
    {
        builder.Property(article => article.ConsumptionType)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired();

        builder.OwnsMany(article => article.Batches, batches =>
        {
            batches.ToTable("FoodBatches");

            batches.WithOwner()
                .HasForeignKey("ArticleEan13");

            batches.Property(batch => batch.Id)
                .HasColumnName("Id")
                .ValueGeneratedNever();

            batches.HasKey(batch => batch.Id);

            batches.Property(batch => batch.RemainingQuantity)
                .IsRequired();

            batches.Property(batch => batch.ExpirationDate)
                .HasConversion(
                    expirationDate => expirationDate.Value,
                    value => new ExpirationDate(value))
                .IsRequired();
        });

        builder.Navigation(article => article.Batches)
            .HasField("_batches")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
