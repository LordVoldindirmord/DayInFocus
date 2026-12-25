namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Привычка пользователя, которую можно отмечать в календаре.
    /// </summary>
    public class HabitEntity
    {
        /// <summary>
        /// Идентификатор привычки.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Название привычки в календаре.
        /// </summary>
        public string Name { get; set; } = null!;

        /// <summary>
        /// Момент создания привычки в UTC.
        /// </summary>
        public DateTimeOffset CreatedAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор владельца привычки.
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