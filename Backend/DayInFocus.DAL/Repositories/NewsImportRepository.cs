using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Repositories;

public sealed class NewsImportRepository(DayInFocusDbContext db) : INewsImportRepository
{
    /// <inheritdoc/>
    public Task<NewsSourceEntity[]> GetSourcesAsync(CancellationToken cancellationToken) =>
        db.NewsSources
            .AsNoTracking()
            .OrderBy(source => source.Id)
            .ToArrayAsync(cancellationToken);

    /// <inheritdoc/>
    public Task<NewsSourceEntity> GetSourceAsync(
        Guid sourceId,
        CancellationToken cancellationToken) =>
            db.NewsSources
                .AsNoTracking()
                .SingleAsync(
                    source => source.Id == sourceId,
                    cancellationToken
                );

    /// <inheritdoc/>
    public async Task<DateTimeOffset> SaveAsync(
        NewsSourceEntity source,
        IReadOnlyCollection<NewsArticleEntity> articles,
        DateTimeOffset fetchedAt,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var current = await db.NewsSources
            .FromSql($"""SELECT * FROM "NewsSources" WHERE "Id" = {source.Id} FOR UPDATE""")
            .SingleAsync(cancellationToken);

        // Другой экземпляр API уже записал выпуск за время загрузки.
        if (current.LastSuccessfulFetchAt is { } saved && saved != source.LastSuccessfulFetchAt)
            return saved;

        if (current.FeedUrl != source.FeedUrl)
            throw new InvalidOperationException("Во время загрузки изменился адрес ленты");

        foreach (var article in articles)
        {
            await db.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO "NewsArticles" ("Id", "NewsSourceId", "ExternalKey", "Title", "Url", "PublishedAt")
                VALUES ({article.Id}, {source.Id}, {article.ExternalKey}, {article.Title}, {article.Url}, {article.PublishedAt})
                ON CONFLICT ("NewsSourceId", "ExternalKey") DO UPDATE SET
                    "Title" = EXCLUDED."Title", "Url" = EXCLUDED."Url", "PublishedAt" = EXCLUDED."PublishedAt"
                """,
                cancellationToken
            );
        }

        current.LastSuccessfulFetchAt = fetchedAt;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return fetchedAt;
    }
}