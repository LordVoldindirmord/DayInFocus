using DayInFocus.Domain.Attributes;
using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Auth
{
    /// <summary>
    /// Завершение входа после первичного выбора тем.
    /// </summary>
    public sealed record CompleteOnboardingRequest
    {
        /// <summary>
        /// Одноразовый токен, полученный при входе или подтверждении почты.
        /// </summary>
        [Required(ErrorMessage = "Укажите временный токен")]
        [MaxLength(1024, ErrorMessage = "Слишком длинный токен")]
        public required string OnboardingToken { get; init; }

        /// <summary>
        /// Идентификаторы выбранных тем. Нужна хотя бы одна существующая тема.
        /// </summary>
        [Required(ErrorMessage = "Укажите выбранные темы")]
        [TopicIds]
        public required Guid[] TopicIds { get; init; }
    }
}