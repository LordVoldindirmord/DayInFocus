using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.InternalModel.Auth
{
    /// <summary>
    /// Настройки бюджета SMTP-попыток одного процесса; перезапуск сбрасывает учет.
    /// </summary>
    public sealed record EmailRateLimitOptions
    {
        /// <summary>
        /// Имя секции конфигурации.
        /// </summary>
        public const string SectionName = "AbuseProtection:Email";

        /// <summary>
        /// Минимальный интервал между попытками на один адрес в секундах.
        /// </summary>
        [Range(1, 86400)]
        public int RecipientIntervalSeconds { get; init; } = 60;

        /// <summary>
        /// Максимум одновременно хранимых адресов получателей.
        /// </summary>
        [Range(1, 100000)]
        public int MaxTrackedRecipients { get; init; } = 512;

        /// <summary>
        /// Общий максимум SMTP-попыток за короткое окно.
        /// </summary>
        [Range(1, 100000)]
        public int BurstLimit { get; init; } = 10;

        /// <summary>
        /// Длительность короткого общего окна в секундах.
        /// </summary>
        [Range(1, 86400)]
        public int BurstWindowSeconds { get; init; } = 60;

        /// <summary>
        /// Общий максимум SMTP-попыток за длительное окно.
        /// </summary>
        [Range(1, 100000)]
        public int LongLimit { get; init; } = 100;

        /// <summary>
        /// Длительность общего длительного окна в секундах; это не квота провайдера.
        /// </summary>
        [Range(1, 86400)]
        public int LongWindowSeconds { get; init; } = 3600;
    }
}