namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Результат одного вытягивания карты Таро пользователем.
    /// </summary>
    public class TarotDrawEntity
    {
        /// <summary>
        /// Первичный ключ вытягивания.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Календарная дата, выбранная пользователем.
        /// </summary>
        public DateOnly SelectedDate { get; set; }

        /// <summary>
        /// Момент вытягивания в UTC, который задает приложение.
        /// </summary>
        public DateTimeOffset DrawnAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ пользователя.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, вытянувший карту.
        /// </summary>
        public UserEntity User { get; set; } = null!;

        /// <summary>
        /// Внешний ключ карты.
        /// <para>Удаление запрещено при наличии связанных записей.</para>
        /// </summary>
        public Guid TarotCardId { get; set; }

        /// <summary>
        /// Вытянутая карта.
        /// </summary>
        public TarotCardEntity TarotCard { get; set; } = null!;
    }
}