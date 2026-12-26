namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Публикация из RSS-ленты, сохраненная для подборки и оценок.
    /// </summary>
    public class NewsArticleEntity
    {
        /// <summary>
        /// Первичный ключ публикации.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Внешний идентификатор публикации. При импорте используется вместе с <see cref="NewsSourceId"/> для поиска записи.
        /// <para>Уникален в БД в пределах источника.</para>
        /// </summary>
        public string ExternalKey { get; set; } = null!;

        /// <summary>
        /// Заголовок из ленты.
        /// <para>Максимальная длина в БД – 500 символов.</para>
        /// </summary>
        public string Title { get; set; } = null!;

        /// <summary>
        /// Ссылка на исходную публикацию.
        /// <para>Максимальная длина в БД – 2048 символов.</para>
        /// </summary>
        public string Url { get; set; } = null!;

        /// <summary>
        /// Момент публикации в UTC. <c>null</c> означает, что дата неизвестна.
        /// </summary>
        public DateTimeOffset? PublishedAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ источника.
        /// <para>Удаление запрещено при наличии связанных записей.</para>
        /// </summary>
        public Guid NewsSourceId { get; set; }

        /// <summary>
        /// Источник публикации.
        /// </summary>
        public NewsSourceEntity NewsSource { get; set; } = null!;

        /// <summary>
        /// Оценки пользователей.
        /// </summary>
        public ICollection<NewsFeedbackEntity> NewsFeedback { get; set; } = new List<NewsFeedbackEntity>();
    }
}