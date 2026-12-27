using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Habits
{
    /// <summary>
    /// Запрос истории выполненных привычек за диапазон календарных дней.
    /// </summary>
    public record HabitHistoryQuery
    {
        /// <summary>
        /// Начальная дата диапазона включительно в формате <c>yyyy-MM-dd</c>.
        /// <para>Обязательное поле. Должна быть не позже <see cref="To"/>;
        /// вместе с <see cref="To"/> задает диапазон не длиннее 366 календарных дней.</para>
        /// </summary>
        [Required(ErrorMessage = "Дата начала обязательна")]
        public DateOnly? From { get; set; }

        /// <summary>
        /// Конечная дата диапазона включительно в формате <c>yyyy-MM-dd</c>.
        /// <para>Обязательное поле. Должна быть не раньше <see cref="From"/>;
        /// вместе с <see cref="From"/> задает диапазон не длиннее 366 календарных дней.</para>
        /// </summary>
        [Required(ErrorMessage = "Дата окончания обязательна")]
        public DateOnly? To { get; set; }
    }
}