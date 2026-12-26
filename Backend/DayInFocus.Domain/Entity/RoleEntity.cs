using Microsoft.AspNetCore.Identity;

namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Роль пользователя в таблице <c>AspNetRoles</c>.
    /// <para><c>Id</c> – первичный ключ UUID. Поля <c>Name</c> и <c>NormalizedName</c> вмещают до 256 символов каждое. Нормализованное имя уникально для заданных значений.</para>
    /// </summary>
    public class RoleEntity : IdentityRole<Guid>
    {
        /// <summary>
        /// Описание назначения роли.
        /// <para>Максимальная длина в БД – 256 символов.</para>
        /// </summary>
        public string RoleDescription { get; set; } = null!;
    }
}