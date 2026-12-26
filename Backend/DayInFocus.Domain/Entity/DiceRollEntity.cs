namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Результат одного броска виртуального шестигранного кубика.
    /// </summary>
    public class DiceRollEntity
    {
        /// <summary>
        /// Первичный ключ броска.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Выпавшее значение. БД допускает целые числа от 1 до 6 включительно.
        /// </summary>
        public int Value { get; set; }

        /// <summary>
        /// Момент броска в UTC, который задает приложение.
        /// </summary>
        public DateTimeOffset RolledAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ пользователя.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, сделавший бросок.
        /// </summary>
        public UserEntity User { get; set; } = null!;
    }
}