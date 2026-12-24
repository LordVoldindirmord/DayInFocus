using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Auth
{
    /// <summary>
    /// Запрос на регистрацию аккаунта пользователя.
    /// </summary>
    public record RegisterRequest
    {
        /// <summary>
        /// Адрес электронной почты пользователя.
        /// <para>Обязательное поле. Должен соответствовать формату Email. Максимальная длина: 256 символов.</para>
        /// <para>При регистрации сервис проверяет, что Email еще не занят.</para>
        /// </summary>
        [Required(ErrorMessage = "Email обязателен для заполнения")]
        [EmailAddress(ErrorMessage = "Введите корректный Email адрес")]
        [MaxLength(256, ErrorMessage = "Максимальная длина Email 256 символов")]
        public string Email { get; init; } = null!;

        /// <summary>
        /// Логин пользователя.
        /// <para>Обязательное поле. Максимальная длина: 256 символов.</para>
        /// <para>Допускаются только латинские буквы A-Z и a-z, цифры 0-9, символы _ и -.</para>
        /// <para>При регистрации сервис проверяет, что логин еще не занят.</para>
        /// </summary>
        [Required(ErrorMessage = "Login обязателен для заполнения")]
        [MaxLength(256, ErrorMessage = "Максимальная длина Login может быть 256 символов")]
        [RegularExpression
        (
            @"^[a-zA-Z0-9_-]+$",
            ErrorMessage = "Login может содержать только буквы, цифры, символы '_', '-'"
        )]
        public string Login { get; init; } = null!;

        /// <summary>
        /// Пароль нового аккаунта.
        /// <para>Обязательное поле. Минимальная длина: 8 символов.</para>
        /// <para>Дополнительные требования к паролю проверяются ASP.NET Identity.</para>
        /// </summary>
        [Required(ErrorMessage = "Пароль обязателен для заполнения")]
        [MinLength(8, ErrorMessage = "Пароль должен содержать минимум 8 символов")]
        public string Password { get; init; } = null!;

        /// <summary>
        /// Подтверждение пароля нового аккаунта.
        /// <para>Обязательное поле. Должно совпадать с <see cref="Password"/>.</para>
        /// </summary>
        [Required(ErrorMessage = "Подтверждение пароля обязательно")]
        [Compare("Password", ErrorMessage = "Пароли не совпадают")]
        public string ConfirmPassword { get; init; } = null!;
    }
}