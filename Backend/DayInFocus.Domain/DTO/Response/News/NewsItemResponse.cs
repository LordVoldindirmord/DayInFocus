using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.DTO.Response.News
{
    /// <summary>
    /// Карточка новостной публикации с оценкой пользователя и объяснением ранжирования.
    /// </summary>
    public sealed record NewsItemResponse
    {
        /// <summary>
        /// Идентификатор карточки. Для офлайн-снимка стабильный идентификатор из файла снимка.
        /// </summary>
        public Guid Id { get; init; }

        /// <summary>
        /// Заголовок публикации. Максимальная длина 500 символов.
        /// </summary>
        public string Title { get; init; } = null!;

        /// <summary>
        /// Абсолютная HTTP(S)-ссылка на публикацию. Максимальная длина 2048 символов.
        /// </summary>
        public string Url { get; init; } = null!;

        /// <summary>
        /// Идентификатор источника публикации.
        /// </summary>
        public Guid SourceId { get; init; }

        /// <summary>
        /// Название источника публикации. Максимальная длина 200 символов.
        /// </summary>
        public string SourceName { get; init; } = null!;

        /// <summary>
        /// Идентификатор темы, определенной через источник публикации.
        /// </summary>
        public Guid TopicId { get; init; }

        /// <summary>
        /// Название темы публикации. Максимальная длина 100 символов.
        /// </summary>
        public string TopicName { get; init; } = null!;

        /// <summary>
        /// Момент публикации в UTC; <c>null</c>, если дата неизвестна.
        /// </summary>
        public DateTimeOffset? PublishedAt { get; init; }

        /// <summary>
        /// Оценка пользователя: <c>true</c> означает «Интересно», <c>false</c> означает «Неинтересно».
        /// <para><c>null</c> до первой оценки, а также для публикации офлайн-снимка.</para>
        /// </summary>
        public bool? IsInteresting { get; init; }

        /// <summary>
        /// Можно ли оценить публикацию. <c>true</c> для сохраненных реальных новостей,
        /// <c>false</c> для публикаций офлайн-снимка.
        /// </summary>
        public bool CanRate { get; init; }

        /// <summary>
        /// Режим происхождения публикации.
        /// </summary>
        public NewsDataMode DataMode { get; init; }

        /// <summary>
        /// Фактические вклады и итоговый балл ранжирования этой публикации.
        /// </summary>
        public NewsRecommendationReasonResponse Reason { get; init; } = new();
    }
}