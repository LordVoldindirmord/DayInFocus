using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.News
{
    /// <summary>
    /// Параметры запроса подборки новостей.
    /// </summary>
    public sealed record NewsFeedQuery
    {
        /// <summary>
        /// Максимальное число публикаций в ответе после ранжирования.
        /// <para>Допустимый диапазон от 1 до 50. Значение по умолчанию 20.</para>
        /// </summary>
        [Range(1, 50, ErrorMessage = "Лимит должен быть от 1 до 50")]
        public int Limit { get; init; } = 20;
    }
}