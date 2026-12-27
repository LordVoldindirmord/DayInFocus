namespace DayInFocus.Domain.DTO.Response.Entertainment
{
    /// <summary>
    /// Результат вытягивания карты Таро.
    /// </summary>
    public sealed record TarotDrawResponse
    {
        /// <summary>
        /// Идентификатор сохраненного вытягивания.
        /// </summary>
        public required Guid Id { get; init; }

        /// <summary>
        /// Календарная дата, выбранная пользователем для вытягивания.
        /// </summary>
        public required DateOnly Date { get; init; }

        /// <summary>
        /// Момент вытягивания в UTC.
        /// </summary>
        public required DateTimeOffset DrawnAt { get; init; }

        /// <summary>
        /// Вытянутая карта из справочника.
        /// </summary>
        public required TarotCardResponse Card { get; init; }

        /// <summary>
        /// Признак развлекательного характера результата. Всегда <c>true</c>.
        /// </summary>
        public bool IsEntertainment { get; init; } = true;
    }
}