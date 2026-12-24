using Microsoft.AspNetCore.Identity;

namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Учетная запись пользователя DayInFocus в таблице <c>AspNetUsers</c>.
    /// </summary>
    /// <remarks>
    /// <para><c>Id</c> хранит обязательный уникальный UUID первичного ключа. EF формирует его при добавлении пользователя.</para>
    /// <para><c>UserName</c> хранит логин, <c>NormalizedUserName</c> служит для поиска без учета регистра.
    /// На регистрации логин обязателен. Столбцы допускают <c>NULL</c> и содержат до 256 символов.
    /// Уникальный индекс БД запрещает повторяющиеся значения <c>NormalizedUserName</c>, кроме <c>NULL</c>.</para>
    /// <para><c>Email</c> хранит адрес, <c>NormalizedEmail</c> служит для поиска без учета регистра.
    /// Identity требует адрес при создании пользователя. Столбцы допускают <c>NULL</c> и содержат до 256 символов.
    /// Уникальный индекс БД запрещает повторяющиеся значения <c>NormalizedEmail</c>, кроме <c>NULL</c>.
    /// <c>EmailConfirmed</c> обязателен и по умолчанию равен <c>false</c> в коде.</para>
    /// <para><c>PasswordHash</c> хранит хеш пароля. <c>SecurityStamp</c> служит для проверки действительности сессий.
    /// <c>ConcurrencyStamp</c> служит для оптимистической блокировки при сохранении учетной записи.
    /// Эти строки допускают <c>NULL</c> и хранятся без заданного максимума длины.</para>
    /// <para><c>PhoneNumber</c> хранит необязательный номер телефона без заданного максимума длины.
    /// <c>PhoneNumberConfirmed</c> и <c>TwoFactorEnabled</c> хранят обязательные логические признаки.
    /// Оба признака по умолчанию равны <c>false</c> в коде.</para>
    /// <para><c>LockoutEnd</c> хранит необязательную дату окончания блокировки с часовым поясом.
    /// <c>LockoutEnabled</c> определяет доступность блокировки, <c>AccessFailedCount</c> хранит счетчик Identity.
    /// Оба значения обязательны, начальный счетчик в коде равен нулю.</para>
    /// </remarks>
    public class UserEntity : IdentityUser<Guid>
    {
        /// <summary>
        /// Момент создания аккаунта.
        /// <para>Обязательное поле <c>timestamp with time zone</c>. PostgreSQL задает значение через <c>now()</c>.</para>
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}