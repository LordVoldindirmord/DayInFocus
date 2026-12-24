using System.ComponentModel.DataAnnotations;
using DayInFocus.Domain.Attributes;

namespace DayInFocus.Domain.DTO.Request.Auth
{
    /// <summary>
    /// Запрос на сброс пароля пользователя по токену из письма.
    /// </summary>
    public record ResetPasswordRequest
    {
        /// <summary>
        /// Id пользователя, для которого сбрасывается пароль.
        /// <para>Обязательное поле. Значение <see cref="Guid.Empty"/> не допускается.</para>
        /// </summary>
        [NotEmptyGuid(ErrorMessage = "Id пользователя должен быть непустым")]
        public Guid UserId { get; init; }

        /// <summary>
        /// Токен сброса пароля, полученный из письма.
        /// <para>Обязательное поле. Максимальная длина: 512 символов.</para>
        /// </summary>
        [Required(ErrorMessage = "Токен обязателен")]
        [MaxLength(512, ErrorMessage = "Максимальная длина токена 512 символов")]
        public string Token { get; init; } = null!;

        /// <summary>
        /// Новый пароль аккаунта.
        /// <para>Обязательное поле. Минимальная длина: 8 символов.</para>
        /// <para>Дополнительные требования к паролю проверяются ASP.NET Identity.</para>
        /// </summary>
        [Required(ErrorMessage = "Пароль обязателен для заполнения")]
        [MinLength(8, ErrorMessage = "Пароль должен содержать минимум 8 символов")]
        public string NewPassword { get; init; } = null!;

        /// <summary>
        /// Подтверждение нового пароля.
        /// <para>Обязательное поле. Должно совпадать с <see cref="NewPassword"/>.</para>
        /// </summary>
        [Required(ErrorMessage = "Пароль обязателен для заполнения")]
        [Compare("NewPassword", ErrorMessage = "Пароли не совпадают")]
        public string ConfirmNewPassword { get; init; } = null!;
    }
}