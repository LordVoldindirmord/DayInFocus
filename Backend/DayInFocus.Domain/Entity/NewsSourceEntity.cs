namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Источник новостей с RSS-лентой для одной темы.
    /// </summary>
    public class NewsSourceEntity
    {
        /// <summary>
        /// Первичный ключ источника.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Название источника для новостной карточки.
        /// <para>Максимальная длина в БД – 200 символов.</para>
        /// </summary>
        public string Name { get; set; } = null!;

        /// <summary>
        /// Адрес RSS-ленты.
        /// <para>Максимальная длина в БД – 2048 символов.</para>
        /// </summary>
        public string FeedUrl { get; set; } = null!;

        /// <summary>
        /// Момент последнего успешного импорта ленты в UTC.
        /// <para><c>null</c> означает, что время успешного импорта еще не зафиксировано.</para>
        /// </summary>
        public DateTimeOffset? LastSuccessfulFetchAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ темы.
        /// <para>Удаление запрещено при наличии связанных записей.</para>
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