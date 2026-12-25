using Microsoft.AspNetCore.Identity;

namespace DayInFocus.Domain.Entity
{
    /// <summary>
    /// Учетная запись пользователя DayInFocus в таблице <c>AspNetUsers</c>.
    /// </summary>
    public class UserEntity : IdentityUser<Guid>
    {
        /// <summary>
        /// Момент создания аккаунта.
        /// </summary>
        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>
        /// Дата рождения пользователя.
        /// </summary>
        public DateOnly? BirthDate { get; set; }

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
