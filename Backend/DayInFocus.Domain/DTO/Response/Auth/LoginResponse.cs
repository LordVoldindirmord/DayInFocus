using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.DTO.Response.Auth
{
    /// <summary>
    /// Данные пользователя, возвращаемые после успешного входа.
    /// </summary>
    public record LoginResponse
    {
        /// <summary>
        /// Роль пользователя, выбранная сервисом для ответа.
        /// <para>Используется первая роль из списка ASP.NET Identity. Если список пуст, используется <see cref="UserRole.User"/>.</para>
        /// </summary>
        public required UserRole Role { get; init; }

        /// <summary>
        /// Логин пользователя.
        /// </summary>
        public required string Login { get; init; }
    }
}