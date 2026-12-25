namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Серверный билет отдельного входа пользователя.
    /// </summary>
    public class UserSessionEntity
    {
        /// <summary>
        /// Идентификатор отдельной сессии.
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Билет аутентификации, защищенный ASP.NET Core Data Protection.
        /// </summary>
        public byte[] ProtectedTicket { get; set; } = null!;

        /// <summary>
        /// Момент истечения сессии в UTC, вычисляемый cookie-аутентификацией.
        /// </summary>
        public DateTimeOffset ExpiresAt { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Идентификатор владельца сессии.
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Пользователь, которому принадлежит сессия.
        /// </summary>
        public UserEntity User { get; set; } = null!;
    }
}