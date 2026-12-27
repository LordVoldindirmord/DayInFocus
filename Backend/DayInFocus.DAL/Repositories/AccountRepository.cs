using System.Data;
using DayInFocus.DAL.Context;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.InternalModel.Account;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.DAL.Repositories
{
    public class AccountRepository : IAccountRepository
    {
        private readonly DayInFocusDbContext _context;

        public AccountRepository(DayInFocusDbContext context)
        {
            _context = context;
        }

        /// <inheritdoc/>
        public async Task<AccountProfileData?> GetProfileAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(
                IsolationLevel.RepeatableRead,
                cancellationToken
            );
            var account = await _context.Users
                .AsNoTracking()
                .Where(user => user.Id == userId)
                .Select(user => new { user.BirthDate })
                .SingleOrDefaultAsync(cancellationToken);

            if (account == null)
                return null;

            var topics = await GetTopicsAsync(
                userId,
                cancellationToken
            );

            await transaction.CommitAsync(cancellationToken);

            return new AccountProfileData
            {
                BirthDate = account.BirthDate,
                Topics = topics,
            };
        }

        /// <inheritdoc/>
        public async Task<AccountProfileData?> UpdateBirthDateAsync(
            Guid userId,
            DateOnly birthDate,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            var account = await FindLockedAccountAsync(
                userId,
                cancellationToken
            );

            if (account == null)
                return null;

            // ExecuteUpdate не затрагивает отслеживаемые Identity сущности и меняет только дату.
            await _context.Users
                .Where(user => user.Id == userId)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        user => user.BirthDate,
                        birthDate
                    ),
                    cancellationToken
                );

            var topics = await GetTopicsAsync(
                userId,
                cancellationToken
            );

            await transaction.CommitAsync(cancellationToken);

            return new AccountProfileData
            {
                BirthDate = birthDate,
                Topics = topics,
            };
        }

        /// <inheritdoc/>
        public async Task<AccountInterestsUpdateResult> UpdateInterestsAsync(
            Guid userId,
            Guid[] topicIds,
            CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);

            // Сначала блокируется каталог тем, затем пользователь, чтобы сохранить единый порядок блокировок.
            await _context.Database.ExecuteSqlRawAsync(
                """LOCK TABLE "NewsTopics" IN SHARE MODE""",
                cancellationToken
            );

            var account = await FindLockedAccountAsync(
                userId,
                cancellationToken
            );

            if (account == null)
            {
                return new AccountInterestsUpdateResult
                {
                    AccountExists = false,
                    AllTopicsExist = false,
                    UpdatedProfile = null,
                };
            }

            var existingCount = await _context.NewsTopics
                .AsNoTracking()
                .CountAsync(
                    topic => topicIds.Contains(topic.Id),
                    cancellationToken
                );

            if (existingCount != topicIds.Length)
            {
                return new AccountInterestsUpdateResult
                {
                    AccountExists = true,
                    AllTopicsExist = false,
                    UpdatedProfile = null,
                };
            }

            // Атомарный upsert обновляет только выбор и создает недостающие связи с нулевым весом.
            await _context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO "UserInterests" ("UserId", "NewsTopicId", "IsSelected", "Weight")
                SELECT {userId}, topic."Id", topic."Id" = ANY({topicIds}), 0
                FROM "NewsTopics" AS topic
                ON CONFLICT ("UserId", "NewsTopicId")
                DO UPDATE SET "IsSelected" = EXCLUDED."IsSelected"
                """,
                cancellationToken
            );

            var topics = await GetTopicsAsync(
                userId,
                cancellationToken
            );

            await transaction.CommitAsync(cancellationToken);

            return new AccountInterestsUpdateResult
            {
                AccountExists = true,
                AllTopicsExist = true,
                UpdatedProfile = new AccountProfileData
                {
                    BirthDate = account.BirthDate,
                    Topics = topics,
                },
            };
        }

        /// <summary>
        /// Получает учетную запись без отслеживания с блокировкой строки до завершения транзакции.
        /// </summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="cancellationToken">Сигнал отмены чтения.</param>
        /// <returns>Заблокированная учетная запись либо <c>null</c>, если она отсутствует.</returns>
        private Task<UserEntity?> FindLockedAccountAsync(
            Guid userId,
            CancellationToken cancellationToken) =>
                _context.Users
                    .FromSql($"""SELECT * FROM "AspNetUsers" WHERE "Id" = {userId} FOR UPDATE""")
                    .AsNoTracking()
                    .SingleOrDefaultAsync(cancellationToken);

        /// <summary>
        /// Формирует каталог тем с отметкой выбора пользователя.
        /// </summary>
        /// <param name="userId">Идентификатор владельца выбора.</param>
        /// <param name="cancellationToken">Сигнал отмены чтения.</param>
        /// <returns>Весь каталог в порядке названия, затем идентификатора; пустой массив при отсутствии тем.</returns>
        private async Task<InterestTopicResponse[]> GetTopicsAsync(
            Guid userId,
            CancellationToken cancellationToken)
        {
            var topics = await (
                from topic in _context.NewsTopics.AsNoTracking()
                join interest in _context.UserInterests.AsNoTracking()
                    on new { TopicId = topic.Id, UserId = userId }
                    equals new { TopicId = interest.NewsTopicId, UserId = interest.UserId }
                    into topicInterests
                from interest in topicInterests.DefaultIfEmpty()
                orderby topic.Name, topic.Id
                select new InterestTopicResponse
                {
                    Id = topic.Id,
                    Name = topic.Name,
                    IsSelected = interest != null && interest.IsSelected,
                }
            ).ToArrayAsync(cancellationToken);

            return topics;
        }
    }
}