namespace DayInFocus.Domain.DTO.Response.News
{
    /// <summary>
    /// Выбор темы пользователем и ее текущий вес по оценкам.
    /// </summary>
    public sealed record NewsTopicWeightResponse
    {
        /// <summary>
        /// Идентификатор темы.
        /// </summary>
        public Guid TopicId { get; init; }

        /// <summary>
        /// Название темы. Максимальная длина 100 символов.
        /// </summary>
        public string Name { get; init; } = null!;

        /// <summary>
        /// <c>true</c>, если пользователь явно выбрал тему в профиле.
        /// </summary>
        public bool IsSelected { get; init; }

        /// <summary>
        /// Поправка по теме по оценкам пользователя в диапазоне от -0.50 до 0.50.
        /// </summary>
        public decimal FeedbackWeight { get; init; }
    }
}