namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Карта Таро из колоды.
    /// </summary>
    public class TarotCardEntity
    {
        /// <summary>
        /// Первичный ключ карты.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Название карты.
        /// <para>Максимальная длина в БД – 100 символов.</para>
        /// </summary>
        public string Name { get; set; } = null!;

        /// <summary>
        /// Значение карты для отображения пользователю.
        /// <para>Максимальная длина в БД – 2000 символов.</para>
        /// </summary>
        public string Meaning { get; set; } = null!;

        /// <summary>
        /// Адрес изображения карты.
        /// <para>Максимальная длина в БД – 2048 символов.</para>
        /// </summary>
        public string ImageUrl { get; set; } = null!;

        // ========================= FK =========================

        /// <summary>
        /// Результаты вытягивания этой карты пользователями.
        /// </summary>
        public ICollection<TarotDrawEntity> Draws { get; set; } = new List<TarotDrawEntity>();
    }
}