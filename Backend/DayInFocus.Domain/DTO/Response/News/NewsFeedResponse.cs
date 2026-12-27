namespace DayInFocus.Domain.DTO.Response.News
{
    /// <summary>
    /// Ранжированная подборка новостей, состояния источников и текущая персонализация пользователя.
    /// </summary>
    public sealed record NewsFeedResponse
    {
        /// <summary>
        /// Публикации после ранжирования и применения лимита; пустой массив, если публикаций нет.
        /// </summary>
        public NewsItemResponse[] Items { get; init; } = [];

        /// <summary>
        /// Состояния всех настроенных источников; пустой массив, если источников нет.
        /// </summary>
        public NewsSourceStatusResponse[] Sources { get; init; } = [];

        /// <summary>
        /// Текущие веса и выбор тем пользователя для всего каталога.
        /// </summary>
        public NewsPersonalizationResponse Personalization { get; init; } = new();
    }
}