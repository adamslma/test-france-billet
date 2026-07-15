using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Ports;
using StockManagement.Domain.Entities;
using StockManagement.Domain.ValueObjects;
using StockManagement.Infrastructure.Persistence;

namespace StockManagement.Infrastructure.Repositories;

public sealed class ArticleRepository : IArticleRepository
{
    private readonly StockManagementDbContext _dbContext;

    public ArticleRepository(StockManagementDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<Article?> GetByEanAsync(Ean13 ean)
    {
        ArgumentNullException.ThrowIfNull(ean);

        return await AggregateQuery()
            .SingleOrDefaultAsync(article => article.Ean13 == ean);
    }

    public async Task<IReadOnlyCollection<Article>> GetAllAsync()
    {
        return await AggregateQuery()
            .ToArrayAsync();
    }

    public async Task SaveAsync(Article article)
    {
        ArgumentNullException.ThrowIfNull(article);

        await TrackAsync(article);
        await _dbContext.SaveChangesAsync();
    }

    public async Task SaveAllAsync(IReadOnlyCollection<Article> articles)
    {
        ArgumentNullException.ThrowIfNull(articles);

        foreach (var article in articles)
        {
            await TrackAsync(article);
        }

        await _dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(Article article)
    {
        ArgumentNullException.ThrowIfNull(article);

        if (_dbContext.Entry(article).State == EntityState.Detached)
        {
            _dbContext.Articles.Attach(article);
        }

        _dbContext.Articles.Remove(article);
        await _dbContext.SaveChangesAsync();
    }

    private IQueryable<Article> AggregateQuery()
    {
        return _dbContext.Articles
            .Include(article => article.StockMovements)
            .Include(article => ((FoodArticle)article).Batches)
            .AsSplitQuery();
    }

    private async Task TrackAsync(Article article)
    {
        if (_dbContext.Entry(article).State != EntityState.Detached)
        {
            return;
        }

        var exists = await _dbContext.Articles
            .AnyAsync(existingArticle => existingArticle.Ean13 == article.Ean13);

        if (exists)
        {
            _dbContext.Articles.Update(article);
        }
        else
        {
            await _dbContext.Articles.AddAsync(article);
        }
    }
}
