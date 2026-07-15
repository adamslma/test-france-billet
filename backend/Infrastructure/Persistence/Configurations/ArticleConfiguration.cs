using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockManagement.Domain.Entities;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Infrastructure.Persistence.Configurations;

internal sealed class ArticleConfiguration : IEntityTypeConfiguration<Article>
{
    public void Configure(EntityTypeBuilder<Article> builder)
    {
        builder.ToTable("Articles");

        builder.HasKey(article => article.Ean13);

        builder.Property(article => article.Ean13)
            .HasConversion(
                ean => ean.Value,
                value => new Ean13(value))
            .HasColumnName("Ean13")
            .HasMaxLength(13)
            .IsFixedLength()
            .ValueGeneratedNever();

        builder.Property(article => article.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(article => article.PriceHt)
            .HasConversion(
                price => price.Amount,
                amount => new Money(amount))
            .HasPrecision(18, 2)
            .IsRequired();

        builder.HasDiscriminator<string>("ArticleType")
            .HasValue<FoodArticle>("Food")
            .HasValue<NonFoodArticle>("NonFood");

        builder.OwnsMany(article => article.StockMovements, movements =>
        {
            movements.ToTable("StockMovements");

            movements.WithOwner()
                .HasForeignKey("ArticleEan13");

            movements.Property<long>("Id")
                .ValueGeneratedOnAdd();

            movements.HasKey("Id");

            movements.Property(movement => movement.Type)
                .HasConversion<string>()
                .HasMaxLength(32)
                .IsRequired();

            movements.Property(movement => movement.Quantity)
                .IsRequired();

            movements.Property(movement => movement.OccurredAt)
                .IsRequired();
        });

        builder.Navigation(article => article.StockMovements)
            .HasField("_stockMovements")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
