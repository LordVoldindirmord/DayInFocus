namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Карта Таро из колоды.
    /// </summary>
    public class TarotCardEntity
    {
        /// <summary>
        /// Идентификатор карты.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Название карты.
        /// </summary>
        public string Name { get; set; } = null!;

        /// <summary>
        /// Текст значения карты для отображения пользователю.
        /// </summary>
        public string Meaning { get; set; } = null!;

        /// <summary>
        /// Обязательный адрес изображения карты.
        /// </summary>
        public string ImageUrl { get; set; } = null!;

        // ========================= FK =========================

        /// <summary>
        /// Результаты вытягивания этой карты пользователями.
        /// </summary>
        public ICollection<TarotDrawEntity> Draws { get; set; } = new List<TarotDrawEntity>();
    }
}
