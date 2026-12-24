using DayInFocus.Domain.Entity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Context
{
    public class DayInFocusDbContext(DbContextOptions<DayInFocusDbContext> options)
        : IdentityDbContext<UserEntity, RoleEntity, Guid>(options)
    {
        public DbSet<UserSessionEntity> UserSessions => Set<UserSessionEntity>();

        /// <inheritdoc/>
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.ApplyConfigurationsFromAssembly(typeof(DayInFocusDbContext).Assembly);
        }
    }
}