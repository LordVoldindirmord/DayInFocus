using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Источник новостей с RSS-лентой для одной темы.
    /// </summary>
    public class NewsSourceEntity
    {
        /// <summary>
        /// Идентификатор источника.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Название источника для новостной карточки.
        /// </summary>
        public string Name { get; set; } = null!;

        /// <summary>
        /// Адрес RSS-ленты.
        /// </summary>
        public string FeedUrl { get; set; } = null!;

        /// <summary>
        /// Тема публикаций этой ленты.
        /// </summary>
        public NewsTopic Topic { get; set; }

        /// <summary>
        /// Момент последнего успешного получения ленты в UTC.
        /// </summary>
        public DateTimeOffset? LastSuccessfulFetchAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Публикации из RSS-ленты источника.
        /// </summary>
        public ICollection<NewsArticleEntity> NewsArticles { get; set; } = new List<NewsArticleEntity>();
    }
}