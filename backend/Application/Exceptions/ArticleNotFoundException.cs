using StockManagement.Domain.ValueObjects;

namespace StockManagement.Application.Exceptions;

public sealed class ArticleNotFoundException : Exception
{
    public ArticleNotFoundException(Ean13 ean)
        : base($"No article with EAN-13 '{ean}' was found.")
    {
        Ean = ean;
    }

    public Ean13 Ean { get; }
}
