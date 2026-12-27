namespace DayInFocus.Domain.DTO.Response.Habits
{
    /// <summary>
    /// Привычка пользователя с признаком выполнения за выбранный день.
    /// </summary>
    public record HabitDayItemResponse
    {
        /// <summary>
        /// Идентификатор привычки.
        /// </summary>
        public required Guid Id { get; init; }

        /// <summary>
        /// Название привычки без лишних пробелов по краям.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Момент создания привычки в UTC.
        /// </summary>
        public required DateTimeOffset CreatedAt { get; init; }

        /// <summary>
        /// <c>true</c>, если за выбранный день сохранена отметка выполнения;
        /// <c>false</c>, если отметка отсутствует.
        /// </summary>
        public required bool IsCompleted { get; init; }
    }
}