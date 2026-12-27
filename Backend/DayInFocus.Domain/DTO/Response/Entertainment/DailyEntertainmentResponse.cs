namespace DayInFocus.Domain.DTO.Response.Entertainment
{
    /// <summary>
    /// Ежедневные развлекательные материалы пользователя на выбранную дату.
    /// </summary>
    public sealed record DailyEntertainmentResponse
    {
        /// <summary>
        /// Выбранная календарная дата в формате <c>yyyy-MM-dd</c>.
        /// </summary>
        public required DateOnly Date { get; init; }

        /// <summary>
        /// Сохраненная или впервые подобранная установка на эту дату.
        /// </summary>
        public required DailyInstallationResponse Installation { get; init; }

        /// <summary>
        /// Гороскоп по дате рождения пользователя; <c>null</c>, если дата рождения не указана.
        /// </summary>
        public HoroscopeResponse? Horoscope { get; init; }
    }
}