namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Отметка о выполнении привычки за календарный день.
    /// </summary>
    public class HabitCompletionEntity
    {
        /// <summary>
        /// Выбранная в календаре дата выполнения.
        /// </summary>
        public DateOnly Date { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор выполненной привычки.
        /// </summary>
        public Guid HabitId { get; set; }

        /// <summary>
        /// Привычка, к которой относится отметка.
        /// </summary>
        public HabitEntity Habit { get; set; } = null!;
    }
}