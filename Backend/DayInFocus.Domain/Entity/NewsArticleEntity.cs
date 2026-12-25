namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Публикация из RSS-ленты, сохраненная для подборки и оценок.
    /// </summary>
    public class NewsArticleEntity
    {
        /// <summary>
        /// Идентификатор публикации в DayInFocus.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Стабильный идентификатор публикации в пределах ленты.
        /// </summary>
        public string ExternalKey { get; set; } = null!;

        /// <summary>
        /// Заголовок из ленты.
        /// </summary>
        public string Title { get; set; } = null!;

        /// <summary>
        /// Ссылка на исходную публикацию.
        /// </summary>
        public string Url { get; set; } = null!;

        /// <summary>
        /// Момент публикации в UTC.
        /// </summary>
        public DateTimeOffset? PublishedAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор источника.
        /// </summary>
        public Guid NewsSourceId { get; set; }

        /// <summary>
        /// Источник публикации.
        /// </summary>
        public NewsSourceEntity NewsSource { get; set; } = null!;

        /// <summary>
        /// Оценки публикации, поставленные пользователями.
        /// </summary>
        public ICollection<NewsFeedbackEntity> NewsFeedback { get; set; } = new List<NewsFeedbackEntity>();
    }
}