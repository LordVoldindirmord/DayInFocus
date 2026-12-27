using DayInFocus.Domain.Entity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Context
{
    public class DayInFocusDbContext(DbContextOptions<DayInFocusDbContext> options)
        : IdentityDbContext<UserEntity, RoleEntity, Guid>(options)
    {
        public DbSet<UserSessionEntity> UserSessions => Set<UserSessionEntity>();

        public DbSet<UserInterestEntity> UserInterests => Set<UserInterestEntity>();

        public DbSet<HabitEntity> Habits => Set<HabitEntity>();

        public DbSet<HabitCompletionEntity> HabitCompletions => Set<HabitCompletionEntity>();

        public DbSet<DiceRollEntity> DiceRolls => Set<DiceRollEntity>();

        public DbSet<TarotCardEntity> TarotCards => Set<TarotCardEntity>();

        public DbSet<TarotDrawEntity> TarotDraws => Set<TarotDrawEntity>();

        public DbSet<InstallationPhraseEntity> InstallationPhrases => Set<InstallationPhraseEntity>();

        public DbSet<HoroscopeEntity> Horoscopes => Set<HoroscopeEntity>();

        public DbSet<DailyInstallationEntity> DailyInstallations => Set<DailyInstallationEntity>();

        public DbSet<NewsTopic> NewsTopics => Set<NewsTopic>();

        public DbSet<NewsSourceEntity> NewsSources => Set<NewsSourceEntity>();

        public DbSet<NewsArticleEntity> NewsArticles => Set<NewsArticleEntity>();

        public DbSet<NewsFeedbackEntity> NewsFeedback => Set<NewsFeedbackEntity>();

        /// <inheritdoc/>
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.ApplyConfigurationsFromAssembly(typeof(DayInFocusDbContext).Assembly);
        }
    }
}