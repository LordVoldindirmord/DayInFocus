namespace DayInFocus.Domain.DTO.Response.Entertainment
{
    /// <summary>
    /// Последнее вытягивание карты Таро пользователя за выбранную дату.
    /// </summary>
    public sealed record LastTarotDrawResponse
    {
        /// <summary>
        /// Запрошенная календарная дата в формате <c>yyyy-MM-dd</c>.
        /// </summary>
        public required DateOnly Date { get; init; }

        /// <summary>
        /// Последнее вытягивание на эту дату; <c>null</c>, если вытягиваний нет.
        /// </summary>
        public TarotDrawResponse? Draw { get; init; }
    }
}