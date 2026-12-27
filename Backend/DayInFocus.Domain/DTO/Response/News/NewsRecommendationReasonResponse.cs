namespace DayInFocus.Domain.DTO.Response.News
{
    /// <summary>
    /// Объяснение балла публикации по фактическим сигналам персонализации пользователя.
    /// </summary>
    public sealed record NewsRecommendationReasonResponse
    {
        /// <summary>
        /// <c>true</c>, если тема публикации выбрана пользователем в профиле.
        /// </summary>
        public bool IsSelectedTopic { get; init; }

        /// <summary>
        /// Бонус выбранной темы: 0.60 для выбранной темы и 0 для остальных тем.
        /// </summary>
        public decimal InterestBonus { get; init; }

        /// <summary>
        /// Поправка по теме по оценкам пользователя в диапазоне от -0.50 до 0.50.
        /// </summary>
        public decimal FeedbackWeight { get; init; }

        /// <summary>
        /// Итоговый балл, равный сумме бонуса выбранной темы и поправки по теме.
        /// </summary>
        public decimal Score { get; init; }

        /// <summary>
        /// Текст, объясняющий фактические сигналы и итоговый балл этой публикации.
        /// </summary>
        public string Summary { get; init; } = string.Empty;
    }
}