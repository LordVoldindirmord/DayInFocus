using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.DAL.Seeder;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.InternalModel.Seed;
using DayInFocus.Domain.InternalModel.Tarot;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Repositories;

public sealed class SeedRepository(
    DayInFocusDbContext db,
    RoleManager<RoleEntity> manager) : ISeedRepository
{
    /// <inheritdoc/>
    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        // До создания таблицы истории у EF еще нет таблицы для блокировки.
        await db.Database.OpenConnectionAsync(cancellationToken);

        try
        {
            await db.Database.ExecuteSqlRawAsync(
                "SELECT pg_advisory_lock(746239015)",
                cancellationToken
            );

            try
            {
                await db.Database.MigrateAsync(cancellationToken);
            }
            finally
            {
                await db.Database.ExecuteSqlRawAsync(
                    "SELECT pg_advisory_unlock(746239015)",
                    CancellationToken.None
                );
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    /// <inheritdoc/>
    public async Task EnsureRolesAsync(
        IReadOnlyCollection<RoleDefinition> roles,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """LOCK TABLE "AspNetRoles" IN SHARE ROW EXCLUSIVE MODE""",
            cancellationToken
        );

        var existing = await manager.Roles
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);

        // Имя Identity определяет роль. Старый ключ допустим, если он не занят другой ролью каталога.
        foreach (var item in existing)
        {
            var definition = roles.SingleOrDefault(role => role.Name == item.Name);

            if (definition == null || item.NormalizedName != manager.NormalizeKey(item.Name)
                || roles.Any(role => role.Id == item.Id && role.Name != item.Name))
                throw new InvalidOperationException($"roles.json, несовместимая роль Identity {item.Id}");
        }

        foreach (var role in roles.Where(role => existing.All(item => item.Name != role.Name)))
        {
            cancellationToken.ThrowIfCancellationRequested();

            var result = await manager.CreateAsync(new RoleEntity
            {
                Id = role.Id,
                Name = role.Name,
                RoleDescription = role.Description,
            });

            if (!result.Succeeded)
                throw new InvalidOperationException($"roles.json, Identity отклонил роль {role.Id}");
        }

        await transaction.CommitAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task AddEntertainmentAsync(
        EntertainmentCatalog catalog,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """LOCK TABLE "InstallationPhrases", "Horoscopes" IN SHARE ROW EXCLUSIVE MODE""",
            cancellationToken
        );

        var phrases = await db.InstallationPhrases
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);
        var horoscopes = await db.Horoscopes
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);

        foreach (var phrase in catalog.Installations.Where(item => phrases.All(row => row.Id != item.Id)))
        {
            if (phrases.Any(row => row.Name == phrase.Name))
                throw new InvalidOperationException($"entertainment.json, другой ключ установки {phrase.Id}");

            db.InstallationPhrases.Add(phrase);
        }

        foreach (var horoscope in catalog.Horoscopes.Where(item => horoscopes.All(row => row.Id != item.Id)))
        {
            if (horoscopes.Any(row => row.Text == horoscope.Text))
                throw new InvalidOperationException($"entertainment.json, другой ключ гороскопа {horoscope.Id}");

            db.Horoscopes.Add(horoscope);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task AddCardsAsync(
        IReadOnlyCollection<TarotCardDefinition> cards,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlRawAsync(
            """LOCK TABLE "TarotCards" IN SHARE ROW EXCLUSIVE MODE""",
            cancellationToken
        );

        var existing = await db.TarotCards.ToDictionaryAsync(
            row => row.Id,
            cancellationToken
        );

        foreach (var card in cards)
        {
            var imageUrl = "/File/tarot/" + card.Image;

            if (existing.TryGetValue(
                card.Id,
                out var saved
            ))
            {
                if (TarotStorage.LegacyPaths.GetValueOrDefault(card.Id) == saved.ImageUrl
                    && imageUrl == "/File" + saved.ImageUrl)
                    saved.ImageUrl = imageUrl;

                continue;
            }

            if (existing.Values.Any(row => row.Name == card.Name || row.ImageUrl == imageUrl))
                throw new InvalidOperationException($"cards.json, другой ключ карты {card.Id}");

            db.TarotCards.Add(new TarotCardEntity
            {
                Id = card.Id,
                Name = card.Name,
                Meaning = card.Meaning,
                ImageUrl = imageUrl,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <inheritdoc/>
    public async Task AddCatalogAsync(
        NewsCatalog catalog,
        CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // Регистрация держит SHARE до добавления всех интересов пользователя.
        await db.Database.ExecuteSqlRawAsync(
            """LOCK TABLE "NewsTopics", "NewsSources" IN SHARE ROW EXCLUSIVE MODE""",
            cancellationToken
        );

        var topics = await db.NewsTopics
            .AsNoTracking()
            .ToArrayAsync(cancellationToken);
        var sources = await db.NewsSources
            .AsNoTracking()
            .ToDictionaryAsync(
                source => source.Id,
                cancellationToken
            );

        foreach (var topic in catalog.Topics.Where(item => topics.All(row => row.Id != item.Id)))
        {
            if (topics.Any(row => row.Name == topic.Name))
                throw new InvalidOperationException($"news.json, другой ключ темы {topic.Id}");

            db.NewsTopics.Add(new NewsTopic { Id = topic.Id, Name = topic.Name });
        }

        foreach (var source in catalog.Sources)
        {
            if (sources.TryGetValue(
                source.Id,
                out var existing
            ))
            {
                if (existing.NewsTopicId != source.TopicId)
                    throw new InvalidOperationException($"news.json, другая тема источника {source.Id}");

                continue;
            }

            if (sources.Values.Any(row => row.FeedUrl == source.FeedUrl))
                throw new InvalidOperationException($"news.json, другой ключ источника {source.Id}");

            db.NewsSources.Add(new NewsSourceEntity
            {
                Id = source.Id,
                NewsTopicId = source.TopicId,
                Name = source.Name,
                FeedUrl = source.FeedUrl,
            });
        }

        await db.SaveChangesAsync(cancellationToken);

        // Берем блокировку владельца до вставки отсутствующей связи, как при записи оценки.
        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO "UserInterests" ("UserId", "NewsTopicId", "IsSelected", "Weight")
            SELECT u."Id", t."Id", FALSE, 0 FROM "AspNetUsers" u CROSS JOIN "NewsTopics" t
            WHERE NOT EXISTS (
                SELECT 1 FROM "UserInterests" i
                WHERE i."UserId" = u."Id" AND i."NewsTopicId" = t."Id"
            )
            ORDER BY u."Id", t."Id"
            FOR KEY SHARE OF u
            ON CONFLICT ("UserId", "NewsTopicId") DO NOTHING
            """,
            cancellationToken
        );

        await transaction.CommitAsync(cancellationToken);
    }
}