using System.Data;
using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Response.News;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.InternalModel.News;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Repositories
{
    public class NewsRepository : INewsRepository
    {
        private readonly DayInFocusDbContext _context;

        public NewsRepository(DayInFocusDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task<NewsFeedData> GetFeedAsync(
            Guid userId,
            int limit,
            IReadOnlyCollection<Guid> sourceIds,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.RepeatableRead,
                cancellationToken
            );
            var topics = await ReadTopicWeightsAsync(
                userId,
                cancellationToken
            );
            NewsArticleData[] articles;
            var sourceIdArray = sourceIds.ToArray();

            if (sourceIdArray.Length == 0)
            {
                articles = [];
            }
            else
            {
                // Оконная функция ограничивает выборку свежими публикациями каждого источника.
                var limitedArticles = _context.NewsArticles
                    .FromSql($"""
                        SELECT * FROM (
                            SELECT a.*, ROW_NUMBER() OVER (
                                PARTITION BY a."NewsSourceId"
                                ORDER BY a."PublishedAt" DESC NULLS LAST, a."Id"
                            ) AS position
                            FROM "NewsArticles" a
                            WHERE a."NewsSourceId" = ANY({sourceIdArray})
                        ) AS ranked
                        WHERE ranked.position <= {limit}
                        """);

                articles = await limitedArticles
                    .AsNoTracking()
                    .Select(article => new NewsArticleData
                    {
                        Id = article.Id,
                        Title = article.Title,
                        Url = article.Url,
                        SourceId = article.NewsSourceId,
                        SourceName = article.NewsSource.Name,
                        TopicId = article.NewsSource.NewsTopicId,
                        TopicName = article.NewsSource.Topic.Name,
                        PublishedAt = article.PublishedAt,
                        IsInteresting = _context.NewsFeedback
                            .Where(feedback => feedback.UserId == userId
                                && feedback.NewsArticleId == article.Id)
                            .Select(feedback => (bool?)feedback.IsInteresting)
                            .FirstOrDefault(),
                    })
                    .ToArrayAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return new NewsFeedData
            {
                Topics = topics,
                Articles = articles,
            };
        }

        /// <inheritdoc/>
        public async Task<NewsFeedbackSaveResult> SetFeedbackAsync(
            Guid userId,
            Guid articleId,
            bool isInteresting,
            Func<int, int, decimal> calculateWeight,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var lockedUser = await LockUserAsync(
                userId,
                cancellationToken
            );

            if (lockedUser == null)
            {
                return new NewsFeedbackSaveResult
                {
                    UserFound = false,
                };
            }

            var article = await _context.NewsArticles
                .AsNoTracking()
                .Where(item => item.Id == articleId)
                .Select(item => new
                {
                    TopicId = item.NewsSource.NewsTopicId,
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (article == null)
            {
                return new NewsFeedbackSaveResult
                {
                    UserFound = true,
                    ArticleFound = false,
                };
            }

            // Оценка сохраняется атомарно, поэтому повторный запрос не создает дубль.
            await _context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO "NewsFeedback" ("UserId", "NewsArticleId", "IsInteresting")
                VALUES ({userId}, {articleId}, {isInteresting})
                ON CONFLICT ("UserId", "NewsArticleId") DO UPDATE
                SET "IsInteresting" = EXCLUDED."IsInteresting"
                """,
                cancellationToken
            );

            var counts = await _context.NewsFeedback
                .Where(feedback => feedback.UserId == userId
                    && feedback.NewsArticle.NewsSource.NewsTopicId == article.TopicId)
                .GroupBy(feedback => feedback.UserId)
                .Select(group => new
                {
                    Positive = group.Count(feedback => feedback.IsInteresting),
                    Negative = group.Count(feedback => !feedback.IsInteresting),
                })
                .SingleAsync(cancellationToken);
            var feedbackWeight = calculateWeight(
                counts.Positive,
                counts.Negative
            );

            // Обновляется только вес темы, чтобы не затереть параллельный выбор темы.
            await _context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO "UserInterests" ("UserId", "NewsTopicId", "IsSelected", "Weight")
                VALUES ({userId}, {article.TopicId}, FALSE, {feedbackWeight})
                ON CONFLICT ("UserId", "NewsTopicId") DO UPDATE
                SET "Weight" = EXCLUDED."Weight"
                """,
                cancellationToken
            );

            var topic = await _context.NewsTopics
                .AsNoTracking()
                .Where(item => item.Id == article.TopicId)
                .Select(item => new
                {
                    item.Id,
                    item.Name,
                    IsSelected = _context.UserInterests
                        .Where(interest => interest.UserId == userId
                            && interest.NewsTopicId == item.Id)
                        .Select(interest => (bool?)interest.IsSelected)
                        .FirstOrDefault() ?? false,
                })
                .SingleAsync(cancellationToken);
            var topicResponse = new NewsTopicWeightResponse
            {
                TopicId = topic.Id,
                Name = topic.Name,
                IsSelected = topic.IsSelected,
                FeedbackWeight = feedbackWeight,
            };

            await transaction.CommitAsync(cancellationToken);

            return new NewsFeedbackSaveResult
            {
                UserFound = true,
                ArticleFound = true,
                Topic = topicResponse,
            };
        }

        /// <inheritdoc/>
        public async Task<NewsTopicWeightResponse[]?> ResetPersonalizationAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            var lockedUser = await LockUserAsync(
                userId,
                cancellationToken
            );

            if (lockedUser == null)
                return null;

            await _context.NewsFeedback
                .Where(feedback => feedback.UserId == userId)
                .ExecuteDeleteAsync(cancellationToken);

            // Сбрасывается только вес, явный выбор тем сохраняется.
            await _context.UserInterests
                .Where(interest => interest.UserId == userId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        interest => interest.Weight,
                        0m
                    ),
                    cancellationToken
                );

            var topics = await ReadTopicWeightsAsync(
                userId,
                cancellationToken
            );

            await transaction.CommitAsync(cancellationToken);

            return topics;
        }

        /// <summary>
        /// Возвращает выбор и веса всех тем каталога для пользователя в текущей транзакции.
        /// </summary>
        /// <param name="userId">Идентификатор владельца персонализации.</param>
        /// <param name="cancellationToken">Токен отмены запросов к БД.</param>
        /// <returns>
        /// Темы по названию и идентификатору; для отсутствующей связи выбор равен <c>false</c>,
        /// а вес равен 0.
        /// </returns>
        /// <exception cref="Exception">Ошибка чтения тем или интересов из БД.</exception>
        private async Task<NewsTopicWeightResponse[]> ReadTopicWeightsAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            return await (
                from topic in _context.NewsTopics
                join interest in _context.UserInterests.Where(i => i.UserId == userId)
                    on topic.Id equals interest.NewsTopicId into matches
                from interest in matches.DefaultIfEmpty()
                orderby topic.Name, topic.Id
                select new NewsTopicWeightResponse
                {
                    TopicId = topic.Id,
                    Name = topic.Name,
                    IsSelected = interest != null && interest.IsSelected,
                    FeedbackWeight = interest == null ? 0m : interest.Weight,
                }
            ).ToArrayAsync(cancellationToken);
        }

        /// <summary>
        /// Блокирует строку пользователя на время текущей транзакции для сериализации изменений.
        /// </summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="cancellationToken">Токен отмены запроса к БД.</param>
        /// <returns>Заблокированная учетная запись либо <c>null</c>, если она отсутствует.</returns>
        /// <exception cref="Exception">Ошибка выполнения запроса к БД.</exception>
        private async Task<UserEntity?> LockUserAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            return await _context.Users
                .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "Id" = {userId} FOR UPDATE""")
                .AsNoTracking()
                .SingleOrDefaultAsync(cancellationToken);
        }
    }
}