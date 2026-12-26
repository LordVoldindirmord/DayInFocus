using DayInFocus.Domain.Enum;

namespace DayInFocus.Domain.DTO.Response.Auth
{
    /// <summary>
    /// Результат проверки данных для входа или первичного выбора тем.
    /// </summary>
    public record LoginResponse
    {
        /// <summary>
        /// При <c>true</c> сессия еще не выдана, при <c>false</c> вход завершен.
        /// </summary>
        public required bool RequiresInterestSelection { get; init; }

        /// <summary>
        /// Доступные темы, пустой список после выдачи сессии.
        /// </summary>
        public IReadOnlyList<InterestTopicResponse> Topics { get; init; } = [];

        /// <summary>
        /// Временный токен только для первичного выбора, <c>null</c> после входа.
        /// </summary>
        public string? OnboardingToken { get; init; }

        /// <summary>
        /// Роль пользователя после входа, <c>null</c> до завершения выбора.
        /// <para>Используется первая роль из списка ASP.NET Identity. Если список пуст, используется <see cref="UserRole.User"/>.</para>
        /// </summary>
        public UserRole? Role { get; init; }

        /// <summary>
        /// Логин пользователя, <c>null</c> до завершения выбора.
        /// </summary>
        public string? Login { get; init; }
    }
}