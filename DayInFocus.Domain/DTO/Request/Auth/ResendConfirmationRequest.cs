using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Auth
{
    /// <summary>
    /// Запрос на повторную отправку письма для подтверждения Email.
    /// </summary>
    public record ResendConfirmationRequest
    {
        /// <summary>
        /// Адрес электронной почты пользователя.
        /// <para>Обязательное поле. Должен соответствовать формату Email. Максимальная длина: 256 символов.</para>
        /// </summary>
        [Required(ErrorMessage = "Email обязателен")]
        [EmailAddress(ErrorMessage = "Некорректный Email")]
        [MaxLength(256, ErrorMessage = "Максимальная длина Email 256 символов")]
        public string Email { get; init; } = null!;
    }
}