using DayInFocus.Domain.DTO.Response.News;

namespace DayInFocus.Domain.InternalModel.News
{
    /// <summary>
    /// Результат сохранения оценки публикации в хранилище.
    /// </summary>
    public sealed record NewsFeedbackSaveResult
    {
        /// <summary>
        /// Найдена ли учетная запись пользователя.
        /// </summary>
        public bool UserFound { get; init; }

        /// <summary>
        /// Найдена ли публикация.
        /// </summary>
        public bool ArticleFound { get; init; }

        /// <summary>
        /// Тема публикации с весом после пересчета; <c>null</c>, если публикация не найдена
        /// или учетная запись пользователя отсутствует.
        /// </summary>
        public NewsTopicWeightResponse? Topic { get; init; }
    }
}