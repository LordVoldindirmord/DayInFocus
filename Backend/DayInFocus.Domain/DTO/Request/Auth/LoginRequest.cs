using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Auth
{
    /// <summary>
    /// Запрос на вход в аккаунт с помощью логина или Email и пароля.
    /// </summary>
    public record LoginRequest
    {
        /// <summary>
        /// Логин или адрес электронной почты пользователя.
        /// <para>Обязательное поле. Максимальная длина: 256 символов.</para>
        /// <para>При наличии символа @ пользователь ищется по Email, иначе по логину.</para>
        /// </summary>
        [Required(ErrorMessage = "Login или Email обязателен для входа в аккаунт")]
        [MaxLength(256, ErrorMessage = "Максимальная длина Email или Login 256 символов")]
        public string LoginOrEmail { get; init; } = null!;

        /// <summary>
        /// Пароль пользователя для входа в аккаунт.
        /// <para>Обязательное поле.</para>
        /// </summary>
        [Required(ErrorMessage = "Пароль обязателен для входа в аккаунт")]
        public string Password { get; init; } = null!;

        /// <summary>
        /// Сохранять ли cookie аутентификации между сеансами браузера.
        /// <para><c>true</c> означает постоянную cookie; <c>false</c> означает сеансовую cookie.</para>
        /// <para>Значение по умолчанию в коде: <c>false</c>.</para>
        /// </summary>
        public bool RememberMe { get; init; }
    }
}