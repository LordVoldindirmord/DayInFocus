namespace DayInFocus.Domain.DTO.Response.News
{
    /// <summary>
    /// Текущее состояние персонализации новостей для всего каталога тем.
    /// </summary>
    public sealed record NewsPersonalizationResponse
    {
        /// <summary>
        /// Веса и выбор всех тем каталога; для неинициализированной связи вес равен нулю.
        /// </summary>
        public NewsTopicWeightResponse[] Topics { get; init; } = [];
    }
}