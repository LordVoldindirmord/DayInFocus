using System.ComponentModel.DataAnnotations;
using DayInFocus.Domain.Attributes;

namespace DayInFocus.Domain.DTO.Request.Auth
{
    /// <summary>
    /// Запрос на подтверждение адреса электронной почты пользователя.
    /// </summary>
    public record ConfirmEmailRequest
    {
        /// <summary>
        /// Id пользователя, для которого подтверждается Email.
        /// <para>Обязательное поле. Значение <see cref="Guid.Empty"/> не допускается.</para>
        /// </summary>
        [NotEmptyGuid(ErrorMessage = "Id пользователя должен быть непустым")]
        public Guid UserId { get; init; }

        /// <summary>
        /// Токен подтверждения Email, полученный из письма.
        /// <para>Обязательное поле. Максимальная длина: 512 символов.</para>
        /// </summary>
        [Required(ErrorMessage = "Токен обязателен")]
        [MaxLength(512, ErrorMessage = "Максимальная длина токена 512 символов")]
        public string Token { get; init; } = null!;
    }
}