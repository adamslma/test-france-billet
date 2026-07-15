using StockManagement.Domain.Entities;
using StockManagement.Domain.ValueObjects;

namespace StockManagement.Application.Ports;

public interface IArticleRepository
{
    Task<Article?> GetByEanAsync(Ean13 ean);

    Task<IReadOnlyCollection<Article>> GetAllAsync();

    Task SaveAsync(Article article);

    Task SaveAllAsync(IReadOnlyCollection<Article> articles);

    Task DeleteAsync(Article article);
}
