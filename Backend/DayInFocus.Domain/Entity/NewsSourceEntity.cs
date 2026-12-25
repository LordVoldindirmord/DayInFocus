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

        // ========================= FK =========================

        /// <summary>
        /// Обязательный внешний ключ темы публикаций этой ленты.
        /// </summary>
        public Guid NewsTopicId { get; set; }

        /// <summary>
        /// Тема публикаций этой ленты.
        /// </summary>
        public NewsTopic Topic { get; set; } = null!;

        /// <summary>
        /// Публикации из RSS-ленты источника.
        /// </summary>
        public ICollection<NewsArticleEntity> NewsArticles { get; set; } = new List<NewsArticleEntity>();
    }
}