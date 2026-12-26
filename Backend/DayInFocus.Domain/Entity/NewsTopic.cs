namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Тема новостей, которую пользователь может выбрать в профиле.
    /// </summary>
    public class NewsTopic
    {
        /// <summary>
        /// Первичный ключ темы.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Название темы для отображения пользователю.
        /// <para>Максимальная длина в БД – 100 символов.</para>
        /// </summary>
        public string Name { get; set; } = null!;

        // ========================= FK =========================

        /// <summary>
        /// Выбор и веса темы.
        /// </summary>
        public ICollection<UserInterestEntity> UserInterests { get; set; } = new List<UserInterestEntity>();
    }
}