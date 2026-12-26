namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Отметка о выполнении привычки за календарный день.
    /// </summary>
    public class HabitCompletionEntity
    {
        /// <summary>
        /// Дата выполнения. Вместе с <see cref="HabitId"/> образует первичный ключ.
        /// </summary>
        public DateOnly Date { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ привычки.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid HabitId { get; set; }

        /// <summary>
        /// Привычка, к которой относится отметка.
        /// </summary>
        public HabitEntity Habit { get; set; } = null!;
    }
}