namespace DayInFocus.Domain.DTO.Response.Habits
{
    /// <summary>
    /// Сведения о привычке пользователя.
    /// </summary>
    public record HabitResponse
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
    }
}