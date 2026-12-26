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
        /// <para>БД хранит до 12 цифр, из них до 6 после запятой.</para>
        /// </summary>
        public decimal Weight { get; set; }

        /// <summary>
        /// Значение <c>true</c> означает, что пользователь явно выбрал тему в профиле.
        /// </summary>
        public bool IsSelected { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ пользователя. Вместе с <see cref="NewsTopicId"/> образует первичный ключ.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, которому принадлежат выбор и вес темы.
        /// </summary>
        public UserEntity User { get; set; } = null!;

        /// <summary>
        /// Внешний ключ темы.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid NewsTopicId { get; set; }

        /// <summary>
        /// Тема, к которой относятся выбор и вес.
        /// </summary>
        public NewsTopic Topic { get; set; } = null!;
    }
}