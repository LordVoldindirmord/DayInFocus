using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.News
{
    /// <summary>
    /// Оценка новостной публикации текущим пользователем.
    /// </summary>
    public sealed record SetNewsFeedbackRequest
    {
        /// <summary>
        /// Оценка публикации: <c>true</c> означает «Интересно», <c>false</c> означает «Неинтересно».
        /// <para>Обязательное поле: отсутствие значения или <c>null</c> отклоняются как 400.</para>
        /// </summary>
        [Required(ErrorMessage = "Укажите, интересна ли публикация")]
        public bool? IsInteresting { get; init; }
    }
}