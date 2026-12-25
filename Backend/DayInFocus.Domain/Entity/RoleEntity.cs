using Microsoft.AspNetCore.Identity;

namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Роль, определяющая права доступа пользователя. Хранится в таблице <c>AspNetRoles</c>.
    /// </summary>
    public class RoleEntity : IdentityRole<Guid>
    {
        /// <summary>
        /// Понятное пользователю описание назначения роли.
        /// </summary>
        public string RoleDescription { get; set; } = null!;
    }
}