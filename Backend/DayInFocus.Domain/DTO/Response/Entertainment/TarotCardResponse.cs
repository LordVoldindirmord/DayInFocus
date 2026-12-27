namespace DayInFocus.Domain.DTO.Response.Entertainment
{
    /// <summary>
    /// Карта Таро для отображения результата вытягивания.
    /// </summary>
    public sealed record TarotCardResponse
    {
        /// <summary>
        /// Идентификатор карты в справочнике.
        /// </summary>
        public required Guid Id { get; init; }

        /// <summary>
        /// Название карты. Максимальная длина 100 символов.
        /// </summary>
        public required string Name { get; init; }

        /// <summary>
        /// Значение карты. Максимальная длина 2000 символов.
        /// </summary>
        public required string Meaning { get; init; }

        /// <summary>
        /// Публичный путь к изображению карты на сервере API, например <c>/tarot/the-fool.webp</c>.
        /// <para>Максимальная длина 2048 символов.</para>
        /// </summary>
        public required string ImageUrl { get; init; }
    }
}