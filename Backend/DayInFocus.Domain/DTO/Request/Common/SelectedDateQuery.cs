using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Common
{
    /// <summary>
    /// Запрос данных за выбранный календарный день.
    /// </summary>
    public record SelectedDateQuery
    {
        /// <summary>
        /// Выбранная календарная дата в формате <c>yyyy-MM-dd</c>.
        /// <para>Обязательное поле. Значение <c>null</c> и отсутствие параметра не допускаются.</para>
        /// </summary>
        [Required(ErrorMessage = "Дата обязательна")]
        public DateOnly? Date { get; set; }
    }
}