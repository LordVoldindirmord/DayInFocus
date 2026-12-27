using DayInFocus.Domain.DTO.Response.News;

namespace DayInFocus.Domain.InternalModel.News
{
    /// <summary>
    /// Согласованный снимок тем пользователя и доступных ему публикаций из БД.
    /// </summary>
    public sealed record NewsFeedData
    {
        /// <summary>
        /// Темы каталога с выбором и весами пользователя.
        /// </summary>
        public NewsTopicWeightResponse[] Topics { get; init; } = [];

        /// <summary>
        /// Публикации источников с оценками пользователя, ограниченные по источнику.
        /// </summary>
        public NewsArticleData[] Articles { get; init; } = [];
    }
}