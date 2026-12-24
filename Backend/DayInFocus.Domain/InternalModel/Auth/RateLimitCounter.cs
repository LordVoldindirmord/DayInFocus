namespace DayInFocus.Domain.InternalModel.Auth
{
    /// <summary>
    /// Счетчик фиксированного окна; доступ синхронизирует владелец хранилища.
    /// </summary>
    public sealed record RateLimitCounter
    {
        /// <summary>
        /// Монотонная отметка начала окна; не продлевается последующими обращениями.
        /// </summary>
        public long StartedAt { get; init; }

        /// <summary>
        /// Количество разрешенных попыток в текущем окне.
        /// </summary>
        public int Count { get; set; }
    }
}