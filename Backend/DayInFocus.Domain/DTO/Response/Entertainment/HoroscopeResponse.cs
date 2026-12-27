using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.DTO.Response.Entertainment
{
    /// <summary>
    /// Развлекательный гороскоп пользователя на выбранную дату.
    /// </summary>
    public sealed record HoroscopeResponse
    {
        /// <summary>
        /// Знак зодиака, рассчитанный по дате рождения пользователя.
        /// </summary>
        public required ZodiacSign ZodiacSign { get; init; }

        /// <summary>
        /// Текст развлекательного гороскопа.
        /// </summary>
        public required string Text { get; init; }

        /// <summary>
        /// Признак развлекательного характера текста. Всегда <c>true</c>.
        /// </summary>
        public bool IsEntertainment { get; init; } = true;
    }
}