using DayInFocus.Domain.DTO.Response.Habits;

namespace DayInFocus.Domain.InternalModel.Habit
{
    /// <summary>
    /// Согласованный набор привычек и выполненных отметок за диапазон дат.
    /// </summary>
    public sealed record HabitHistoryData
    {
        /// <summary>
        /// Текущие привычки владельца, отсортированные по времени создания и идентификатору.
        /// <para>Всегда массив, в том числе пустой.</para>
        /// </summary>
        public HabitResponse[] Habits { get; init; } = [];

        /// <summary>
        /// Только сохраненные выполненные отметки, отсортированные по дате и идентификатору привычки.
        /// <para>Всегда массив, в том числе пустой.</para>
        /// </summary>
        public HabitCompletionResponse[] Completions { get; init; } = [];
    }
}