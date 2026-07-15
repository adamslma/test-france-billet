using StockManagement.Domain.Entities;
using StockManagement.Domain.Enums;
using StockManagement.Domain.Exceptions;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Domain.Factories;

public static class ArticleFactory
{
    public static Article Create(
        ArticleType? type,
        Ean13 ean13,
        string name,
        Money priceHt,
        int? initialQuantity,
        ExpirationDate? initialExpirationDate,
        ConsumptionType? consumptionType,
        PackagingLevel? packagingLevel)
    {
        return (type, consumptionType, packagingLevel) switch
        {
            (ArticleType.Food, { } foodConsumptionType, null) => FoodArticle.Create(
                ean13,
                name,
                priceHt,
                foodConsumptionType,
                initialQuantity,
                initialExpirationDate),

            (ArticleType.NonFood, null, { } nonFoodPackagingLevel)
                when initialQuantity is null && initialExpirationDate is null =>
                new NonFoodArticle(
                    ean13,
                    name,
                    priceHt,
                    nonFoodPackagingLevel),

            (ArticleType.Food, null, _) => throw new DomainException(
                "A food article requires a consumption type."),

            (ArticleType.Food, _, { }) => throw new DomainException(
                "A food article cannot have a packaging level."),

            (ArticleType.NonFood, { }, _) => throw new DomainException(
                "A non-food article cannot have a consumption type."),

            (ArticleType.NonFood, _, null) => throw new DomainException(
                "A non-food article requires a packaging level."),

            (ArticleType.NonFood, _, _) => throw new DomainException(
                "A non-food article cannot contain an initial food batch."),

            _ => throw new DomainException("The article type is not supported.")
        };
    }
}
