namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Результат одного броска виртуального шестигранного кубика.
    /// </summary>
    public class DiceRollEntity
    {
        /// <summary>
        /// Идентификатор броска.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Выпавшее значение от 1 до 6.
        /// </summary>
        public int Value { get; set; }

        /// <summary>
        /// Фактический момент броска в UTC.
        /// </summary>
        public DateTimeOffset RolledAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор пользователя, сделавшего бросок.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, сделавший бросок.
        /// </summary>
        public UserEntity User { get; set; } = null!;
    }
}
