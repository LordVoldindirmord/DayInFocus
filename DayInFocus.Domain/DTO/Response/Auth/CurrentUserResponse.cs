using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.DTO.Response.Auth
{
    /// <summary>
    /// Данные текущего пользователя из claims аутентификационной cookie.
    /// </summary>
    public record CurrentUserResponse
    {
        /// <summary>
        /// Логин пользователя; <c>null</c>, если соответствующий claim отсутствует.
        /// </summary>
        public string? UserName { get; init; }

        /// <summary>
        /// Первая роль из claims; <c>null</c>, если роль отсутствует или не распознана.
        /// </summary>
        public UserRole? Role { get; init; }
    }
}