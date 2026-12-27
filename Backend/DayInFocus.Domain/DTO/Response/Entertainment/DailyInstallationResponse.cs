namespace DayInFocus.Domain.DTO.Response.Entertainment
{
    /// <summary>
    /// Ежедневная развлекательная установка пользователя на выбранную дату.
    /// </summary>
    public sealed record DailyInstallationResponse
    {
        /// <summary>
        /// Название установки. Максимальная длина в БД – 100 символов.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Текст установки. Максимальная длина в БД – 2000 символов.
        /// </summary>
        public required string Description { get; init; }

        /// <summary>
        /// Признак развлекательного характера текста. Всегда <c>true</c>.
        /// </summary>
        public bool IsEntertainment { get; init; } = true;
    }
}