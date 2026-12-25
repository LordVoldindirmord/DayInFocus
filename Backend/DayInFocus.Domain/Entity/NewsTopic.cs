namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Тема новостей, которую пользователь может выбрать в профиле.
    /// </summary>
    public class NewsTopic
    {
        /// <summary>
        /// Идентификатор темы.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Название темы для отображения пользователю.
        /// </summary>
        public string Name { get; set; } = null!;

        // ========================= FK =========================

        /// <summary>
        /// Выбор и веса этой темы для пользователей.
        /// </summary>
        public ICollection<UserInterestEntity> UserInterests { get; set; } = new List<UserInterestEntity>();
    }
}
