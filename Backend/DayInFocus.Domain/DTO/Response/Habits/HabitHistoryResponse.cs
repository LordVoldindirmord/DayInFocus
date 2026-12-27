namespace DayInFocus.Domain.DTO.Response.Habits
{
    /// <summary>
    /// История привычек пользователя и выполненных отметок за диапазон дат.
    /// </summary>
    public record HabitHistoryResponse
    {
        /// <summary>
        /// Начальная дата диапазона включительно.
        /// </summary>
        public required DateOnly From { get; init; }

        /// <summary>
        /// Конечная дата диапазона включительно.
        /// </summary>
        public required DateOnly To { get; init; }

        /// <summary>
        /// Текущие привычки пользователя, отсортированные по времени создания и идентификатору.
        /// <para>Всегда массив, в том числе пустой.</para>
        /// </summary>
        public HabitResponse[] Habits { get; init; } = [];

        /// <summary>
        /// Только сохраненные выполненные отметки в запрошенном диапазоне,
        /// отсортированные по дате и идентификатору привычки.
        /// <para>Всегда массив, в том числе пустой.</para>
        /// </summary>
        public HabitCompletionResponse[] Completions { get; init; } = [];
    }
}