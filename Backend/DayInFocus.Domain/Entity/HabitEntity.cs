namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Привычка пользователя, которую можно отмечать в календаре.
    /// </summary>
    public class HabitEntity
    {
        /// <summary>
        /// Первичный ключ привычки.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Название привычки в календаре.
        /// <para>Максимальная длина в БД – 100 символов.</para>
        /// </summary>
        public string Name { get; set; } = null!;

        /// <summary>
        /// Момент создания привычки в UTC, который задает приложение.
        /// </summary>
        public DateTimeOffset CreatedAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ владельца.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Владелец привычки.
        /// </summary>
        public UserEntity User { get; set; } = null!;

        /// <summary>
        /// Отметки о выполнении привычки.
        /// </summary>
        public ICollection<HabitCompletionEntity> HabitCompletions { get; set; } = new List<HabitCompletionEntity>();
    }
}