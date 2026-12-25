namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Установка конкретного пользователя на календарный день.
    /// </summary>
    public class DailyInstallationEntity
    {
        /// <summary>
        /// Календарная дата, для которой предназначена установка.
        /// </summary>
        public DateOnly Date { get; set; }

        public string Name { get; set; } = null!;

        /// <summary>
        /// Текст установки.
        /// </summary>
        public string Description { get; set; } = null!;

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор пользователя, которому принадлежит установка.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, которому принадлежит установка.
        /// </summary>
        public UserEntity User { get; set; } = null!;
    }
}
