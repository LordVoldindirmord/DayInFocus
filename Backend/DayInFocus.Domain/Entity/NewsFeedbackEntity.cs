namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Текущая оценка публикации одним пользователем.
    /// </summary>
    public class NewsFeedbackEntity
    {
        /// <summary>
        /// Оценка публикации.
        /// </summary>
        public bool IsInteresting { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор пользователя, поставившего оценку.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, поставивший оценку.
        /// </summary>
        public UserEntity User { get; set; } = null!;

        /// <summary>
        /// Идентификатор оцененной публикации.
        /// </summary>
        public Guid NewsArticleId { get; set; }

        /// <summary>
        /// Публикация, которой поставили оценку.
        /// </summary>
        public NewsArticleEntity NewsArticle { get; set; } = null!;
    }
}