namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Выбор темы новостей пользователем и ее вес для персонализации подборки.
    /// </summary>
    /// <remarks>
    /// У каждого пользователя должна быть запись для каждой темы. Флаг явного выбора
    /// и вес хранятся вместе, но являются разными характеристиками: вес может меняться
    /// из-за оценки публикаций и не определяет, выбрал ли пользователь тему в профиле.
    /// </remarks>
    public class UserInterestEntity
    {
        /// <summary>
        /// Вес темы для персонализации новостной подборки.
        /// </summary>
        public decimal Weight { get; set; }

        /// <summary>
        /// Признак того, что пользователь явно выбрал тему в профиле.
        /// </summary>
        public bool IsSelected { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор пользователя.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, которому принадлежат выбор и вес темы.
        /// </summary>
        public UserEntity User { get; set; } = null!;

        /// <summary>
        /// Идентификатор темы, к которой относятся выбор и вес.
        /// </summary>
        public Guid NewsTopicId { get; set; }

        /// <summary>
        /// Тема, к которой относятся выбор и вес.
        /// </summary>
        public NewsTopic Topic { get; set; } = null!;
    }
}
