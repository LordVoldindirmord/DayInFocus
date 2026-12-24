using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.InternalModel.Auth
{
    /// <summary>
    /// Настройки ограничения новых попыток входа в одном процессе.
    /// </summary>
    public sealed record LoginRateLimitOptions
    {
        /// <summary>
        /// Имя секции конфигурации.
        /// </summary>
        public const string SectionName = "AbuseProtection:Login";

        /// <summary>
        /// Длительность окна попыток одного аккаунта в секундах.
        /// </summary>
        [Range(1, 3600)]
        public int WindowSeconds { get; init; } = 60;

        /// <summary>
        /// Максимум всех попыток входа за окно, включая успешные; успех не сбрасывает бюджет.
        /// </summary>
        [Range(1, 100000)]
        public int AttemptLimit { get; init; } = 5;

        /// <summary>
        /// Максимум одновременно хранимых счетчиков аккаунтов и неизвестных идентификаторов.
        /// </summary>
        [Range(1, 100000)]
        public int MaxTrackedAccounts { get; init; } = 2048;
    }
}