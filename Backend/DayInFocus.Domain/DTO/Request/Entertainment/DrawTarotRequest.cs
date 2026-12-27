using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Entertainment
{
    /// <summary>
    /// Запрос на вытягивание карты Таро на выбранную календарную дату.
    /// </summary>
    public sealed record DrawTarotRequest
    {
        /// <summary>
        /// Календарная дата вытягивания в формате <c>yyyy-MM-dd</c>.
        /// <para>Обязательное поле. Отсутствие значения или <c>null</c> дает ошибку 400.</para>
        /// </summary>
        [Required(ErrorMessage = "Укажите дату в формате yyyy-MM-dd")]
        public DateOnly? Date { get; init; }
    }
}