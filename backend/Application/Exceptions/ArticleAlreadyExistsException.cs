using StockManagement.Domain.ValueObjects;

namespace StockManagement.Application.Exceptions;

public sealed class ArticleAlreadyExistsException : Exception
{
    public ArticleAlreadyExistsException(Ean13 ean)
        : base($"An article with EAN-13 '{ean}' already exists.")
    {
        Ean = ean;
    }

    public Ean13 Ean { get; }
}
