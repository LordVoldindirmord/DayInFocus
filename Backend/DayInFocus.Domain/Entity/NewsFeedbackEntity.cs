namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Текущая оценка публикации одним пользователем.
    /// </summary>
    public class NewsFeedbackEntity
    {
        /// <summary>
        /// Значение <c>true</c> означает «Интересно», <c>false</c> – «Неинтересно». Отсутствие записи означает, что оценки еще нет.
        /// </summary>
        public bool IsInteresting { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ пользователя. Вместе с <see cref="NewsArticleId"/> образует первичный ключ.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, поставивший оценку.
        /// </summary>
        public UserEntity User { get; set; } = null!;

        /// <summary>
        /// Внешний ключ публикации.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid NewsArticleId { get; set; }

        /// <summary>
        /// Публикация, которой поставили оценку.
        /// </summary>
        public NewsArticleEntity NewsArticle { get; set; } = null!;
    }
}