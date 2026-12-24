using Microsoft.AspNetCore.Identity;

namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Роль, определяющая права доступа пользователя. Хранится в таблице <c>AspNetRoles</c>.
    /// </summary>
    /// <remarks>
    /// <para><c>Id</c> хранит обязательный уникальный UUID первичного ключа.
    /// Начальным ролям UUID назначает миграция. Для обычных новых ролей ключ формирует EF.</para>
    /// <para><c>Name</c> хранит имя роли. Identity проверяет обязательность имени при создании.
    /// <c>NormalizedName</c> служит для поиска без учета регистра. Оба столбца допускают <c>NULL</c>
    /// и содержат до 256 символов. Уникальный индекс БД запрещает повторяющиеся значения <c>NormalizedName</c>, кроме <c>NULL</c>.</para>
    /// <para><c>ConcurrencyStamp</c> применяется при оптимистической блокировке.
    /// Столбец допускает <c>NULL</c> и хранит строку без заданного максимума длины.</para>
    /// </remarks>
    public class RoleEntity : IdentityRole<Guid>
    {
        /// <summary>
        /// Понятное пользователю описание назначения роли.
        /// <para>Обязательное поле в БД с максимальной длиной 256 символов.</para>
        /// </summary>
        public string RoleDescription { get; set; } = null!;
    }
}