namespace DayInFocus.Domain.DTO.Response.News
{
    /// <summary>
    /// Результат сохранения оценки публикации и вес ее темы после пересчета.
    /// </summary>
    public sealed record NewsFeedbackResponse
    {
        /// <summary>
        /// Идентификатор оцененной публикации.
        /// </summary>
        public Guid ArticleId { get; init; }

        /// <summary>
        /// Сохраненная оценка: <c>true</c> означает «Интересно», <c>false</c> означает «Неинтересно».
        /// </summary>
        public bool IsInteresting { get; init; }

        /// <summary>
        /// Тема публикации с весом после сохранения оценки.
        /// </summary>
        public NewsTopicWeightResponse Topic { get; init; } = new();
    }
}