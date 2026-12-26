namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Установка конкретного пользователя на календарный день.
    /// </summary>
    public class DailyInstallationEntity
    {
        /// <summary>
        /// Календарная дата установки. Вместе с <see cref="UserId"/> образует первичный ключ.
        /// </summary>
        public DateOnly Date { get; set; }

        /// <summary>
        /// Название установки.
        /// <para>Максимальная длина в БД – 100 символов.</para>
        /// </summary>
        public string Name { get; set; } = null!;

        /// <summary>
        /// Текст установки.
        /// <para>Максимальная длина в БД – 2000 символов.</para>
        /// </summary>
        public string Description { get; set; } = null!;

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ пользователя.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, которому принадлежит установка.
        /// </summary>
        public UserEntity User { get; set; } = null!;
    }
}