namespace DayInFocus.Domain.DTO.Response.Auth
{
    /// <summary>
    /// Тема для первичной настройки интересов.
    /// </summary>
    public sealed record InterestTopicResponse
    {
        /// <summary>
        /// Идентификатор темы для сохранения выбора.
        /// </summary>
        public required Guid Id { get; init; }

        /// <summary>
        /// Название темы в каталоге.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Текущий выбор пользователя, включая выбор до миграции.
        /// </summary>
        public required bool IsSelected { get; init; }
    }
}