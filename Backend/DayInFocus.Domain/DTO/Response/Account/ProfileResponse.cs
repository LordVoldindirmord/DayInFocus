using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.DTO.Response.Account
{
    /// <summary>
    /// Профиль текущего пользователя с каталогом тем интересов.
    /// </summary>
    public sealed record ProfileResponse
    {
        /// <summary>
        /// Дата рождения в формате <c>yyyy-MM-dd</c> либо <c>null</c>, если дата не указана.
        /// </summary>
        public required DateOnly? BirthDate { get; init; }

        /// <summary>
        /// Возраст в полных годах на текущую календарную дату либо <c>null</c>,
        /// если дата рождения не указана.
        /// </summary>
        public required int? Age { get; init; }

        /// <summary>
        /// Знак зодиака по дате рождения либо <c>null</c>, если дата рождения не указана.
        /// </summary>
        public required ZodiacSign? ZodiacSign { get; init; }

        /// <summary>
        /// Весь каталог тем в порядке названия, затем идентификатора. Пустой каталог
        /// возвращается пустым массивом.
        /// </summary>
        public required InterestTopicResponse[] Topics { get; init; }
    }
}