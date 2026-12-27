using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Habits
{
    /// <summary>
    /// Запрос на установку отметки выполнения привычки за календарный день.
    /// </summary>
    public record SetHabitCompletionRequest
    {
        /// <summary>
        /// Дата отметки в формате <c>yyyy-MM-dd</c>.
        /// <para>Обязательное поле. Значение <c>null</c> и отсутствие поля не допускаются.</para>
        /// </summary>
        [Required(ErrorMessage = "Дата отметки обязательна")]
        public DateOnly? Date { get; init; }

        /// <summary>
        /// Признак выполнения привычки за указанный день.
        /// <para>Обязательное поле. Значение <c>true</c> создает отметку, <c>false</c> удаляет ее.
        /// Отсутствие поля не допускается, явное значение <c>false</c> допустимо.</para>
        /// </summary>
        [Required(ErrorMessage = "Признак выполнения обязателен")]
        public bool? IsCompleted { get; init; }
    }
}