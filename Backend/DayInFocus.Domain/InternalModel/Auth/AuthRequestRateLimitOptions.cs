using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.InternalModel.Auth
{
    /// <summary>
    /// Ограничения HTTP-запросов авторизации в одном процессе; IP берется из соединения.
    /// </summary>
    public sealed record AuthRequestRateLimitOptions
    {
        /// <summary>
        /// Имя секции конфигурации.
        /// </summary>
        public const string SectionName = "AbuseProtection:Requests";

        /// <summary>
        /// Длительность фиксированных окон HTTP-запросов в секундах.
        /// </summary>
        [Range(1, 3600)]
        public int WindowSeconds { get; init; } = 60;

        /// <summary>
        /// Максимум запросов входа с одного IP за окно.
        /// </summary>
        [Range(1, 100000)]
        public int LoginLimit { get; init; } = 20;

        /// <summary>
        /// Максимум регистраций с одного IP за окно, включая неуспешные запросы.
        /// </summary>
        [Range(1, 100000)]
        public int RegistrationLimit { get; init; } = 5;

        /// <summary>
        /// Общий максимум запросов восстановления и повторного подтверждения с одного IP.
        /// </summary>
        [Range(1, 100000)]
        public int EmailLimit { get; init; } = 10;

        /// <summary>
        /// Общий максимум запросов подтверждения почты, первичного выбора тем и смены пароля с одного IP.
        /// </summary>
        [Range(1, 100000)]
        public int TokenLimit { get; init; } = 20;

        /// <summary>
        /// Общий максимум запросов защищаемых маршрутов за окно.
        /// </summary>
        [Range(1, 100000)]
        public int GlobalLimit { get; init; } = 120;

        /// <summary>
        /// Максимум одновременно хранимых IP в каждой из четырех групп маршрутов.
        /// </summary>
        [Range(1, 100000)]
        public int MaxTrackedIps { get; init; } = 512;

        /// <summary>
        /// Максимум одновременно выполняемых запросов авторизации; очередь ожидания отсутствует.
        /// </summary>
        [Range(1, 1024)]
        public int ConcurrentRequests { get; init; } = 4;
    }
}