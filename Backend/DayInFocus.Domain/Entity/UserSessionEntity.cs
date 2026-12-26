namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Серверный билет отдельного входа пользователя.
    /// </summary>
    public class UserSessionEntity
    {
        /// <summary>
        /// Первичный ключ сессии.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Билет аутентификации, защищенный ASP.NET Core Data Protection. Хранится в БД как <c>bytea</c>.
        /// </summary>
        public byte[] ProtectedTicket { get; set; } = null!;

        /// <summary>
        /// Момент истечения сессии в UTC, который задает cookie-аутентификация.
        /// </summary>
        public DateTimeOffset ExpiresAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Внешний ключ владельца.
        /// <para>Каскадное удаление.</para>
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, которому принадлежит сессия.
        /// </summary>
        public UserEntity User { get; set; } = null!;
    }
}