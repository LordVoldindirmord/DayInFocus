namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Серверный билет отдельного входа пользователя.
    /// </summary>
    public class UserSessionEntity
    {
        /// <summary>
        /// Идентификатор отдельной сессии.
        /// <para>Обязательный уникальный первичный ключ типа <c>uuid</c>. Сервис генерирует его при входе.</para>
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// Идентификатор владельца сессии.
        /// <para>Обязательный индексируемый внешний ключ типа <c>uuid</c>. При удалении аккаунта БД удаляет его сессии каскадно.</para>
        /// </summary>
        public Guid UserId { get; set; }

        /// <summary>
        /// Билет аутентификации, защищенный ASP.NET Core Data Protection.
        /// <para>Обязательное поле <c>bytea</c> без заданного максимума длины в модели.</para>
        /// </summary>
        public byte[] ProtectedTicket { get; set; } = null!;

        /// <summary>
        /// Момент истечения сессии в UTC, вычисляемый cookie-аутентификацией.
        /// <para>Обязательное индексируемое поле <c>timestamp with time zone</c>.</para>
        /// </summary>
        public DateTimeOffset ExpiresAt { get; set; }
    }
}