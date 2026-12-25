namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Результат одного вытягивания карты Таро пользователем.
    /// </summary>
    public class TarotDrawEntity
    {
        /// <summary>
        /// Идентификатор вытягивания.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Календарный день, к которому пользователь отнес вытягивание.
        /// </summary>
        public DateOnly SelectedDate { get; set; }

        /// <summary>
        /// Фактический момент вытягивания карты в UTC.
        /// </summary>
        public DateTimeOffset DrawnAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор пользователя, вытянувшего карту.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, вытянувший карту.
        /// </summary>
        public UserEntity User { get; set; } = null!;

        /// <summary>
        /// Идентификатор вытянутой карты.
        /// </summary>
        public Guid TarotCardId { get; set; }

        /// <summary>
        /// Вытянутая карта.
        /// </summary>
        public TarotCardEntity TarotCard { get; set; } = null!;
    }
}
