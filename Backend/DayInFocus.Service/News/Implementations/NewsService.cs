using System.Globalization;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Request.News;
using DayInFocus.Domain.DTO.Response.News;
using DayInFocus.Domain.Enum;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Auth.Interfaces;
using DayInFocus.Service.Common.Interfaces;
using DayInFocus.Service.News.Interfaces;

namespace DayInFocus.Service.News.Implementations
{
    public class NewsService : INewsService
    {
        private const decimal SelectedTopicBonus = 0.60m;
        private const decimal FeedbackStep = 0.02m;
        private const decimal MinFeedbackWeight = -0.50m;
        private const decimal MaxFeedbackWeight = 0.50m;

        private readonly INewsRepository _newsRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly INewsImporter _importer;
        private readonly IServiceExecutor _executor;

        public NewsService(
            INewsRepository newsRepository,
            ICurrentUserService currentUser,
            INewsImporter importer,
            IServiceExecutor executor)
        {
            _newsRepository = newsRepository;
            _currentUser = currentUser;
            _importer = importer;
            _executor = executor;
        }

        /// <inheritdoc/>
        public Task<InternalResponse<NewsFeedResponse>> GetFeedAsync(
            NewsFeedQuery request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<NewsFeedResponse>(
                async () =>
                {
                    var userId = _currentUser.UserId;

                    if (userId is null || userId == Guid.Empty)
                        return CreatorResponse.Unauthorized<NewsFeedResponse>("Пользователь не авторизован");

                    if (request is null || request.Limit < 1 || request.Limit > 50)
                        return CreatorResponse.BadRequest<NewsFeedResponse>("Лимит должен быть от 1 до 50");

                    // Обновление RSS и чтение снимков не должны удерживать транзакцию БД.
                    var statuses = await _importer.RefreshAsync(cancellationToken);
                    var orderedStatuses = statuses
                        .OrderBy(status => status.Name)
                        .ThenBy(status => status.Id)
                        .ToArray();
                    var statusById = orderedStatuses.ToDictionary(status => status.Id);
                    var sourceIds = statusById.Keys.ToArray();
                    var feedData = await _newsRepository.GetFeedAsync(
                        userId.Value,
                        request.Limit,
                        sourceIds,
                        cancellationToken
                    );
                    var topics = feedData.Topics;
                    var topicById = topics.ToDictionary(topic => topic.TopicId);
                    var items = new List<NewsItemResponse>();
                    var sourcesWithArticles = new HashSet<Guid>();

                    foreach (var article in feedData.Articles)
                    {
                        sourcesWithArticles.Add(article.SourceId);
                        topicById.TryGetValue(
                            article.TopicId,
                            out var topic
                        );
                        var isSelectedTopic = topic?.IsSelected ?? false;
                        var feedbackWeight = topic?.FeedbackWeight ?? 0m;
                        var dataMode = statusById[article.SourceId].State == NewsSourceState.Available
                            ? NewsDataMode.Live
                            : NewsDataMode.Cached;

                        items.Add(new NewsItemResponse
                        {
                            Id = article.Id,
                            Title = article.Title,
                            Url = article.Url,
                            SourceId = article.SourceId,
                            SourceName = article.SourceName,
                            TopicId = article.TopicId,
                            TopicName = article.TopicName,
                            PublishedAt = article.PublishedAt,
                            IsInteresting = article.IsInteresting,
                            CanRate = true,
                            DataMode = dataMode,
                            Reason = CreateReason(
                                isSelectedTopic,
                                feedbackWeight
                            ),
                        });
                    }

                    var sampleStatuses = orderedStatuses
                        .Where(status => status.State == NewsSourceState.Unavailable
                            && !sourcesWithArticles.Contains(status.Id))
                        .ToArray();

                    foreach (var status in sampleStatuses)
                    {
                        var samples = await _importer.GetSamplesAsync(
                            status.Id,
                            cancellationToken
                        );

                        foreach (var sample in samples)
                        {
                            topicById.TryGetValue(
                                status.TopicId,
                                out var topic
                            );
                            var isSelectedTopic = topic?.IsSelected ?? false;
                            var feedbackWeight = topic?.FeedbackWeight ?? 0m;
                            var reason = CreateReason(
                                isSelectedTopic,
                                feedbackWeight
                            );

                            items.Add(sample with
                            {
                                SourceName = status.Name,
                                TopicId = status.TopicId,
                                TopicName = topic?.Name ?? sample.TopicName,
                                Reason = reason,
                            });
                        }
                    }

                    var response = new NewsFeedResponse
                    {
                        Items = MixTopics(
                            items,
                            request.Limit
                        ),
                        Sources = orderedStatuses,
                        Personalization = new NewsPersonalizationResponse
                        {
                            Topics = topics,
                        },
                    };

                    return CreatorResponse.Ok(
                        response,
                        "Новостная подборка получена"
                    );
                },
                $"{nameof(NewsService)}.{nameof(GetFeedAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<NewsFeedbackResponse>> SetFeedbackAsync(
            Guid articleId,
            SetNewsFeedbackRequest request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<NewsFeedbackResponse>(
                async () =>
                {
                    var userId = _currentUser.UserId;

                    if (userId is null || userId == Guid.Empty)
                        return CreatorResponse.Unauthorized<NewsFeedbackResponse>("Пользователь не авторизован");

                    if (articleId == Guid.Empty)
                        return CreatorResponse.BadRequest<NewsFeedbackResponse>("Не указан идентификатор публикации");

                    if (request?.IsInteresting is null)
                        return CreatorResponse.BadRequest<NewsFeedbackResponse>("Укажите, интересна ли публикация");

                    var isInteresting = request.IsInteresting.Value;
                    var result = await _newsRepository.SetFeedbackAsync(
                        userId.Value,
                        articleId,
                        isInteresting,
                        CalculateFeedbackWeight,
                        cancellationToken
                    );

                    if (!result.UserFound)
                        return CreatorResponse.Unauthorized<NewsFeedbackResponse>("Пользователь не найден");

                    if (!result.ArticleFound || result.Topic is null)
                        return CreatorResponse.NotFound<NewsFeedbackResponse>("Публикация не найдена");

                    return CreatorResponse.Ok(
                        new NewsFeedbackResponse
                        {
                            ArticleId = articleId,
                            IsInteresting = isInteresting,
                            Topic = result.Topic,
                        },
                        "Оценка публикации сохранена"
                    );
                },
                $"{nameof(NewsService)}.{nameof(SetFeedbackAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<NewsPersonalizationResponse>> ResetPersonalizationAsync(
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<NewsPersonalizationResponse>(
                async () =>
                {
                    var userId = _currentUser.UserId;

                    if (userId is null || userId == Guid.Empty)
                        return CreatorResponse.Unauthorized<NewsPersonalizationResponse>("Пользователь не авторизован");

                    var topics = await _newsRepository.ResetPersonalizationAsync(
                        userId.Value,
                        cancellationToken
                    );

                    if (topics is null)
                        return CreatorResponse.Unauthorized<NewsPersonalizationResponse>("Пользователь не найден");

                    var response = new NewsPersonalizationResponse
                    {
                        Topics = topics,
                    };

                    return CreatorResponse.Ok(
                        response,
                        "Персонализация новостей сброшена"
                    );
                },
                $"{nameof(NewsService)}.{nameof(ResetPersonalizationAsync)}",
                cancellationToken
            );

        /// <summary>
        /// Чередует темы пропорционально их весам, выдавая по одной публикации каждой темы перед повторами.
        /// </summary>
        /// <param name="items">Публикации с рассчитанными баллами.</param>
        /// <param name="limit">Верхняя граница размера выдачи.</param>
        /// <returns>Подборка с сохранением порядка свежести внутри каждой темы.</returns>
        private static NewsItemResponse[] MixTopics(
            List<NewsItemResponse> items,
            int limit)
        {
            var topics = new PriorityQueue<Queue<NewsItemResponse>, (decimal Turn, decimal Score, long Date, Guid Id)>();
            foreach (var group in items.GroupBy(item => item.TopicId))
            {
                var articles = group
                    .OrderByDescending(item => item.PublishedAt)
                    .ThenBy(item => item.Id);
                var queue = new Queue<NewsItemResponse>(articles);
                Enqueue(
                    queue,
                    0m
                );
            }

            var result = new List<NewsItemResponse>(limit);
            while (result.Count < limit && topics.TryDequeue(out var articles, out var priority))
            {
                var article = articles.Dequeue();
                result.Add(article);

                if (articles.Count > 0)
                    Enqueue(
                        articles,
                        priority.Turn + 1m / (1m + article.Reason.Score)
                    );
            }

            return result.ToArray();

            void Enqueue(
                Queue<NewsItemResponse> articles,
                decimal turn)
            {
                var next = articles.Peek();
                topics.Enqueue(
                    articles,
                    (turn, -next.Reason.Score, -(next.PublishedAt?.UtcTicks ?? 0L), next.Id)
                );
            }
        }

        /// <summary>
        /// Рассчитывает поправку темы по числу положительных и отрицательных оценок пользователя.
        /// <para>Передается в хранилище как делегат и вызывается внутри транзакции записи оценки.</para>
        /// </summary>
        /// <param name="positiveCount">Число оценок «Интересно» по теме.</param>
        /// <param name="negativeCount">Число оценок «Неинтересно» по теме.</param>
        /// <returns>Поправка в диапазоне от -0.50 до 0.50 с шагом 0.02.</returns>
        private static decimal CalculateFeedbackWeight(
            int positiveCount,
            int negativeCount)
        {
            return Math.Clamp(
                FeedbackStep * (positiveCount - negativeCount),
                MinFeedbackWeight,
                MaxFeedbackWeight
            );
        }

        /// <summary>
        /// Формирует вклады и текст причины ранжирования публикации.
        /// </summary>
        /// <param name="isSelectedTopic">Выбрана ли тема публикации пользователем.</param>
        /// <param name="feedbackWeight">Поправка темы по оценкам пользователя.</param>
        /// <returns>Балл, оба числовых вклада и поясняющий текст для этой публикации.</returns>
        private static NewsRecommendationReasonResponse CreateReason(
            bool isSelectedTopic,
            decimal feedbackWeight)
        {
            var interestBonus = isSelectedTopic ? SelectedTopicBonus : 0m;
            var score = interestBonus + feedbackWeight;
            var summary = CreateSummary(
                isSelectedTopic,
                interestBonus,
                feedbackWeight,
                score
            );

            return new NewsRecommendationReasonResponse
            {
                IsSelectedTopic = isSelectedTopic,
                InterestBonus = interestBonus,
                FeedbackWeight = feedbackWeight,
                Score = score,
                Summary = summary,
            };
        }

        /// <summary>
        /// Составляет понятный текст причины с фактическими значениями вкладов и итогового балла.
        /// </summary>
        /// <param name="isSelectedTopic">Выбрана ли тема публикации пользователем.</param>
        /// <param name="interestBonus">Бонус выбранной темы.</param>
        /// <param name="feedbackWeight">Поправка темы по оценкам.</param>
        /// <param name="score">Итоговый балл публикации.</param>
        /// <returns>Текст причины ранжирования.</returns>
        private static string CreateSummary(
            bool isSelectedTopic,
            decimal interestBonus,
            decimal feedbackWeight,
            decimal score)
        {
            var topicPart = isSelectedTopic
                ? "Тема выбрана: бонус " + FormatDecimal(interestBonus) + "."
                : "Тема не выбрана: бонус " + FormatDecimal(interestBonus) + ".";
            var weightText = feedbackWeight > 0m
                ? "+" + FormatDecimal(feedbackWeight)
                : FormatDecimal(feedbackWeight);

            return topicPart
                + " Поправка по теме: " + weightText + "."
                + " Итоговый балл: " + FormatDecimal(score) + ".";
        }

        /// <summary>
        /// Форматирует числовое значение для текста причины независимо от локали.
        /// </summary>
        /// <param name="value">Значение для форматирования.</param>
        /// <returns>Строка с двумя знаками после точки.</returns>
        private static string FormatDecimal(decimal value)
        {
            return value.ToString(
                "0.00",
                CultureInfo.InvariantCulture
            );
        }
    }
}