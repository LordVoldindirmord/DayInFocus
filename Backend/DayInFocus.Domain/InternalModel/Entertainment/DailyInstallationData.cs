using DayInFocus.Domain.DTO.Response.Entertainment;

namespace DayInFocus.Domain.InternalModel.Entertainment
{
    /// <summary>
    /// Данные ежедневной установки и даты рождения владельца, полученные одной операцией.
    /// </summary>
    public sealed record DailyInstallationData
    {
        /// <summary>
        /// Сохраненная или впервые созданная установка на запрошенную дату.
        /// </summary>
        public required DailyInstallationResponse Installation { get; init; }

        /// <summary>
        /// Дата рождения владельца; <c>null</c>, если дата не указана.
        /// </summary>
        public DateOnly? BirthDate { get; init; }

        /// <summary>Гороскопы по возрастанию ключа. Без даты рождения набор пуст.</summary>
        public required string[] Horoscopes { get; init; }
    }
}