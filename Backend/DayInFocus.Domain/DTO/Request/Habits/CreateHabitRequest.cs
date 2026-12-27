using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Habits
{
    /// <summary>
    /// Запрос на создание привычки текущего пользователя.
    /// </summary>
    public record CreateHabitRequest
    {
        /// <summary>
        /// Название привычки.
        /// <para>Обязательное поле. После <c>Trim()</c> должно содержать от 1 до 100 символов.
        /// Сервис сохраняет обрезанное значение.</para>
        /// </summary>
        [Required(ErrorMessage = "Название привычки обязательно для заполнения")]
        public string Name { get; init; } = null!;
    }
}