namespace DayInFocus.Domain.InternalModel.News
{
    /// <summary>
    /// Данные сохраненной публикации с оценкой пользователя для формирования подборки.
    /// </summary>
    public sealed record NewsArticleData
    {
        /// <summary>
        /// Идентификатор публикации.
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
        /// <para><c>null</c>, если оценки еще нет.</para>
        /// </summary>
        public bool? IsInteresting { get; init; }
    }
}