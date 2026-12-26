using Microsoft.AspNetCore.Identity;

namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Учетная запись пользователя в таблице <c>AspNetUsers</c>.
    /// <para><c>Id</c> – первичный ключ UUID. Поля <c>UserName</c>, <c>NormalizedUserName</c>, <c>Email</c> и <c>NormalizedEmail</c> вмещают до 256 символов каждое.</para>
    /// <para>В БД уникальны заданные значения <c>NormalizedUserName</c> и <c>NormalizedEmail</c>.</para>
    /// </summary>
    public class UserEntity : IdentityUser<Guid>
    {
        /// <summary>
        /// Момент создания аккаунта в UTC.
        /// <para>Если приложение не передало значение, БД подставляет <c>CURRENT_TIMESTAMP</c>.</para>
        /// </summary>
        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>
        /// Дата рождения пользователя без времени. <c>null</c> означает, что дата не указана.
        /// <para>Если дата указана, БД проверяет, что пользователю не менее 6 полных лет.</para>
        /// </summary>
        public DateOnly? BirthDate { get; set; }

        /// <summary>
        /// Завершил ли пользователь первичный выбор тем. Последующее редактирование интересов флаг не меняет.
        /// <para>В БД поле обязательно, по умолчанию <c>false</c>. Приложение устанавливает <c>true</c>
        /// в одной транзакции с сохранением первичного выбора.</para>
        /// </summary>
        public bool IsOnboardingCompleted { get; set; }

        // ========================= FK =========================

        /// <summary>
        /// Сессии пользователя.
        /// </summary>
        public ICollection<UserSessionEntity> UserSessions { get; set; } = new List<UserSessionEntity>();

        /// <summary>
        /// Выбор и веса тем новостей для персонализации подборки.
        /// </summary>
        public ICollection<UserInterestEntity> UserInterests { get; set; } = new List<UserInterestEntity>();

        /// <summary>
        /// Привычки пользователя.
        /// </summary>
        public ICollection<HabitEntity> Habits { get; set; } = new List<HabitEntity>();

        /// <summary>
        /// Броски кубика, сделанные пользователем.
        /// </summary>
        public ICollection<DiceRollEntity> DiceRolls { get; set; } = new List<DiceRollEntity>();

        /// <summary>
        /// Карты Таро, вытянутые пользователем.
        /// </summary>
        public ICollection<TarotDrawEntity> TarotDraws { get; set; } = new List<TarotDrawEntity>();

        /// <summary>
        /// Развлекательные установки пользователя по календарным дням.
        /// </summary>
        public ICollection<DailyInstallationEntity> DailyInstallations { get; set; } = new List<DailyInstallationEntity>();

        /// <summary>
        /// Оценки новостных публикаций, поставленные пользователем.
        /// </summary>
        public ICollection<NewsFeedbackEntity> NewsFeedback { get; set; } = new List<NewsFeedbackEntity>();
    }
}