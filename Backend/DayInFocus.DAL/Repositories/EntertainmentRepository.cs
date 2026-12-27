using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Response.Entertainment;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.InternalModel.Entertainment;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Repositories
{
    public sealed class EntertainmentRepository : IEntertainmentRepository
    {
        private readonly DayInFocusDbContext _context;

        public EntertainmentRepository(DayInFocusDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task<DailyInstallationData?> GetOrCreateDailyInstallationAsync(
            Guid userId,
            DateOnly date,
            Func<int, int> selectIndex,
            CancellationToken cancellationToken)
        {
            // Дата рождения и установка читаются в одной операции с атомарной вставкой.
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var birthDate = await _context.Users
                .AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => user.BirthDate)
                .FirstOrDefaultAsync(cancellationToken);

            string[] horoscopes = birthDate == null ? [] : await _context.Horoscopes
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => item.Text)
                .ToArrayAsync(cancellationToken);

            if (birthDate != null && horoscopes.Length == 0)
                return null;

            var saved = _context.DailyInstallations
                .AsNoTracking()
                .Where(item => item.UserId == userId && item.Date == date)
                .Select(item => new DailyInstallationResponse
                {
                    Name = item.Name,
                    Description = item.Description,
                    IsEntertainment = true,
                });
            var installation = await saved.SingleOrDefaultAsync(cancellationToken);

            if (installation == null)
            {
                var phrases = await _context.InstallationPhrases
                    .AsNoTracking()
                    .OrderBy(item => item.Id)
                    .ToArrayAsync(cancellationToken);

                if (phrases.Length == 0)
                    return null;

                var phrase = phrases[selectIndex(phrases.Length)];

                await _context.Database.ExecuteSqlAsync(
                    $"""
                    INSERT INTO "DailyInstallations" ("UserId", "Date", "Name", "Description")
                    VALUES ({userId}, {date}, {phrase.Name}, {phrase.Description})
                    ON CONFLICT ("UserId", "Date") DO NOTHING
                    """,
                    cancellationToken
                );

                // В гонке возвращаем фактически сохраненный текст из выигравшей транзакции.
                installation = await saved.SingleAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);

            return new DailyInstallationData
            {
                Installation = installation,
                BirthDate = birthDate,
                Horoscopes = horoscopes,
            };
        }

        /// <inheritdoc/>
        public async Task<TarotDrawResponse?> GetLastTarotDrawAsync(
            Guid userId,
            DateOnly date,
            CancellationToken cancellationToken)
        {
            return await _context.TarotDraws
                .AsNoTracking()
                .Where(item => item.UserId == userId && item.SelectedDate == date)
                .OrderByDescending(item => item.DrawnAt)
                .ThenByDescending(item => item.Id)
                .Select(item => new TarotDrawResponse
                {
                    Id = item.Id,
                    Date = item.SelectedDate,
                    DrawnAt = item.DrawnAt,
                    Card = new TarotCardResponse
                    {
                        Id = item.TarotCardId,
                        Name = item.TarotCard.Name,
                        Meaning = item.TarotCard.Meaning,
                        ImageUrl = item.TarotCard.ImageUrl,
                    },
                    IsEntertainment = true,
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<TarotCardResponse?> CreateTarotDrawAsync(
            Guid id,
            Guid userId,
            DateOnly date,
            DateTimeOffset drawnAt,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var cards = await _context.TarotCards
                .FromSqlRaw("""SELECT * FROM "TarotCards" ORDER BY random() LIMIT 1 FOR SHARE""")
                .AsNoTracking()
                .ToListAsync(cancellationToken);

            if (cards.Count == 0)
                return null;

            var card = cards[0];
            var draw = new TarotDrawEntity
            {
                Id = id,
                SelectedDate = date,
                DrawnAt = drawnAt,
                UserId = userId,
                TarotCardId = card.Id,
            };

            _context.TarotDraws.Add(draw);
            await _context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new TarotCardResponse
            {
                Id = card.Id,
                Name = card.Name,
                Meaning = card.Meaning,
                ImageUrl = card.ImageUrl,
            };
        }

        /// <inheritdoc/>
        public async Task<DiceRollResponse?> GetLastDiceRollAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            return await _context.DiceRolls
                .AsNoTracking()
                .Where(item => item.UserId == userId)
                .OrderByDescending(item => item.RolledAt)
                .ThenByDescending(item => item.Id)
                .Select(item => new DiceRollResponse
                {
                    Id = item.Id,
                    Value = item.Value,
                    RolledAt = item.RolledAt,
                })
                .FirstOrDefaultAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task AddDiceRollAsync(
            Guid id,
            int value,
            DateTimeOffset rolledAt,
            Guid userId,
            CancellationToken cancellationToken)
        {
            var roll = new DiceRollEntity
            {
                Id = id,
                Value = value,
                RolledAt = rolledAt,
                UserId = userId,
            };

            _context.DiceRolls.Add(roll);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}