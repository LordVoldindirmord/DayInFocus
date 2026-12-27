using DayInFocus.Domain.DTO.Response.Auth;

namespace DayInFocus.Domain.InternalModel.Account
{
    /// <summary>
    /// Данные профиля пользователя для формирования ответа сервисом.
    /// </summary>
    public sealed record AccountProfileData
    {
        /// <summary>
        /// Дата рождения без времени либо <c>null</c>, если она не указана.
        /// </summary>
        public required DateOnly? BirthDate { get; init; }

        /// <summary>
        /// Весь каталог тем с отметкой выбора пользователя в порядке названия, затем идентификатора.
        /// </summary>
        public required InterestTopicResponse[] Topics { get; init; }
    }
}