using System.ComponentModel.DataAnnotations;

namespace DayInFocus.Domain.DTO.Request.Account
{
    /// <summary>
    /// Запрос на обновление даты рождения текущего пользователя.
    /// </summary>
    public sealed record UpdateBirthDateRequest
    {
        /// <summary>
        /// Дата рождения без времени в формате <c>yyyy-MM-dd</c>.
        /// <para>Обязательное значение. Не может быть позже текущей календарной даты
        /// и давать возраст меньше шести полных лет.</para>
        /// </summary>
        [Required(ErrorMessage = "Укажите дату рождения")]
        public DateOnly? BirthDate { get; init; }
    }
}