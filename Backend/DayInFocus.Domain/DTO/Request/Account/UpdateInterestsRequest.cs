using DayInFocus.Domain.Attributes;
using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Account
{
    /// <summary>
    /// Запрос на полную замену выбранных тем интересов текущего пользователя.
    /// </summary>
    public sealed record UpdateInterestsRequest
    {
        /// <summary>
        /// Идентификаторы выбранных тем.
        /// <para>Обязательный массив из 1-100 уникальных непустых GUID.
        /// Каждый идентификатор должен существовать в актуальном каталоге тем.</para>
        /// </summary>
        [Required(ErrorMessage = "Укажите выбранные темы")]
        [TopicIds]
        public Guid[]? TopicIds { get; init; }
    }
}