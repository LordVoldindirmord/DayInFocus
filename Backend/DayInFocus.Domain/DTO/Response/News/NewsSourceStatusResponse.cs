using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.DTO.Response.News
{
    /// <summary>
    /// Состояние источника новостей после попытки обновления.
    /// </summary>
    public sealed record NewsSourceStatusResponse
    {
        /// <summary>
        /// Идентификатор источника.
        /// </summary>
        public Guid Id { get; init; }

        /// <summary>
        /// Название источника. Максимальная длина 200 символов.
        /// </summary>
        public string Name { get; init; } = null!;

        /// <summary>
        /// Идентификатор темы источника.
        /// </summary>
        public Guid TopicId { get; init; }

        /// <summary>
        /// Состояние последней попытки обновления источника.
        /// </summary>
        public NewsSourceState State { get; init; }

        /// <summary>
        /// Момент последнего успешного импорта в UTC; <c>null</c>, если успешного импорта еще не было.
        /// </summary>
        public DateTimeOffset? LastSuccessfulFetchAt { get; init; }

        /// <summary>
        /// Пояснение состояния или ошибки обновления; <c>null</c>, если пояснение не требуется.
        /// </summary>
        public string? Message { get; init; }
    }
}