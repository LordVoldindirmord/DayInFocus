namespace DayInFocus.Domain.DTO.Response.Habits
{
    /// <summary>
    /// Дневная выдача привычек пользователя за выбранную дату.
    /// </summary>
    public record HabitsForDateResponse
    {
        /// <summary>
        /// Дата, за которую возвращены привычки.
        /// </summary>
        public required DateOnly Date { get; init; }

        /// <summary>
        /// Привычки пользователя, отсортированные по времени создания и идентификатору.
        /// <para>Всегда массив, в том числе пустой.</para>
        /// </summary>
        public HabitDayItemResponse[] Habits { get; init; } = [];
    }
}