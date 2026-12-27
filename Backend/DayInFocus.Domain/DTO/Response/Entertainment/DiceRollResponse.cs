namespace DayInFocus.Domain.DTO.Response.Entertainment
{
    /// <summary>
    /// Результат броска виртуального шестигранного кубика.
    /// </summary>
    public sealed record DiceRollResponse
    {
        /// <summary>
        /// Идентификатор сохраненного броска.
        /// </summary>
        public required Guid Id { get; init; }

        /// <summary>
        /// Выпавшее значение от 1 до 6 включительно.
        /// </summary>
        public required int Value { get; init; }

        /// <summary>
        /// Момент броска в UTC.
        /// </summary>
        public required DateTimeOffset RolledAt { get; init; }
    }
}