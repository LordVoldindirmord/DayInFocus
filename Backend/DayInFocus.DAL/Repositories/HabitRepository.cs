using System.Data;
using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Response.Habits;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.InternalModel.Habit;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Repositories
{
    public class HabitRepository : IHabitRepository
    {
        private readonly DayInFocusDbContext _context;

        public HabitRepository(DayInFocusDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task<HabitDayItemResponse[]> GetHabitsForDateAsync(
            Guid userId,
            DateOnly date,
            CancellationToken cancellationToken)
        {
            return await _context.Habits
                .AsNoTracking()
                .Where(habit => habit.UserId == userId)
                .OrderBy(habit => habit.CreatedAt)
                .ThenBy(habit => habit.Id)
                .Select(habit => new HabitDayItemResponse
                {
                    Id = habit.Id,
                    Name = habit.Name,
                    CreatedAt = habit.CreatedAt,
                    IsCompleted = habit.HabitCompletions.Any(completion => completion.Date == date),
                })
                .ToArrayAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task CreateHabitAsync(
            HabitEntity habit,
            CancellationToken cancellationToken)
        {
            await _context.Habits.AddAsync(
                habit,
                cancellationToken
            );
            await _context.SaveChangesAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<bool> SetCompletionAsync(
            Guid userId,
            Guid habitId,
            DateOnly date,
            bool isCompleted,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            // Блокировка строки привычки по владельцу сериализует изменения отметок этой привычки.
            var lockedHabits = await _context.Habits
                .FromSql(
                    $"""
                    SELECT *
                    FROM "Habits"
                    WHERE "Id" = {habitId} AND "UserId" = {userId}
                    FOR UPDATE
                    """
                )
                .ToListAsync(cancellationToken);

            if (lockedHabits.Count == 0)
                return false;

            if (isCompleted)
            {
                // Совпадение составного ключа игнорируется, поэтому повторная вставка безопасна.
                await _context.Database.ExecuteSqlAsync(
                    $"""
                    INSERT INTO "HabitCompletions" ("HabitId", "Date")
                    VALUES ({habitId}, {date})
                    ON CONFLICT ("HabitId", "Date") DO NOTHING
                    """,
                    cancellationToken
                );
            }
            else
            {
                await _context.Database.ExecuteSqlAsync(
                    $"""
                    DELETE FROM "HabitCompletions"
                    WHERE "HabitId" = {habitId} AND "Date" = {date}
                    """,
                    cancellationToken
                );
            }

            await transaction.CommitAsync(cancellationToken);

            return true;
        }

        /// <inheritdoc/>
        public async Task<HabitHistoryData> GetHistoryAsync(
            Guid userId,
            DateOnly from,
            DateOnly to,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.RepeatableRead,
                cancellationToken
            );

            var habits = await _context.Habits
                .AsNoTracking()
                .Where(habit => habit.UserId == userId)
                .OrderBy(habit => habit.CreatedAt)
                .ThenBy(habit => habit.Id)
                .Select(habit => new HabitResponse
                {
                    Id = habit.Id,
                    Name = habit.Name,
                    CreatedAt = habit.CreatedAt,
                })
                .ToArrayAsync(cancellationToken);

            var completions = await _context.HabitCompletions
                .AsNoTracking()
                .Where(completion => completion.Habit.UserId == userId
                    && completion.Date >= from
                    && completion.Date <= to)
                .OrderBy(completion => completion.Date)
                .ThenBy(completion => completion.HabitId)
                .Select(completion => new HabitCompletionResponse
                {
                    HabitId = completion.HabitId,
                    Date = completion.Date,
                    IsCompleted = true,
                })
                .ToArrayAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new HabitHistoryData
            {
                Habits = habits,
                Completions = completions,
            };
        }
    }
}