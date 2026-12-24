using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.Entity;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Repositories
{
    public class UserSessionRepository : IUserSessionRepository
    {
        private readonly DayInFocusDbContext _context;

        public UserSessionRepository(DayInFocusDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task CreateAsync(
            UserSessionEntity session,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            // Очистка по индексу срока при следующем входе, без фонового таймера.
            await _context.UserSessions
                .Where(existing => existing.ExpiresAt <= now)
                .ExecuteDeleteAsync(cancellationToken);

            await _context.UserSessions.AddAsync(
                session,
                cancellationToken
            );
            await _context.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public Task<UserSessionEntity?> FindActiveAsync(
            Guid id,
            DateTimeOffset now,
            CancellationToken cancellationToken) =>
                _context.UserSessions
                    .AsNoTracking()
                    .SingleOrDefaultAsync(
                        session => session.Id == id && session.ExpiresAt > now,
                        cancellationToken
                    );

        /// <inheritdoc/>
        public async Task RenewAsync(
            UserSessionEntity session,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            // UPDATE не восстанавливает удаленную logout запись даже при параллельном запросе.
            await _context.UserSessions
                .Where(existing => existing.Id == session.Id && existing.ExpiresAt > now)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(
                            existing => existing.UserId,
                            session.UserId
                        )
                        .SetProperty(
                            existing => existing.ProtectedTicket,
                            session.ProtectedTicket
                        )
                        .SetProperty(
                            existing => existing.ExpiresAt,
                            session.ExpiresAt
                        ),
                    cancellationToken
                );
        }

        /// <inheritdoc/>
        public async Task RemoveAsync(
            Guid id,
            CancellationToken cancellationToken)
        {
            await _context.UserSessions
                .Where(session => session.Id == id)
                .ExecuteDeleteAsync(cancellationToken);
        }
    }
}