namespace DayInFocus.Domain.DTO.Response.Habits
{
    /// <summary>
    /// Сохраненная отметка выполнения привычки за календарный день.
    /// </summary>
    public record HabitCompletionResponse
    {
        /// <summary>
        /// Идентификатор привычки.
        /// </summary>
        public required Guid HabitId { get; init; }

        /// <summary>
        /// Дата отметки.
        /// </summary>
        public required DateOnly Date { get; init; }

        /// <summary>
        /// Признак выполнения привычки. В истории и результате установки всегда <c>true</c>.
        /// </summary>
        public required bool IsCompleted { get; init; }
    }
}