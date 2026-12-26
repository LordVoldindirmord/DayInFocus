using DayInFocus.DAL.Context;
using DayInFocus.Domain.DTO.Response.Auth;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Auth.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DayInFocus.Service.Auth.Implementations
{
    public sealed class OnboardingService : IOnboardingService
    {
        private readonly DayInFocusDbContext _context;
        private readonly UserManager<UserEntity> _userManager;
        private readonly TimeProvider _clock;

        public OnboardingService(
            DayInFocusDbContext context,
            UserManager<UserEntity> userManager,
            TimeProvider clock)
        {
            _context = context;
            _userManager = userManager;
            _clock = clock;
        }

        /// <inheritdoc/>
        public async Task<IReadOnlyList<InterestTopicResponse>> GetTopicsAsync(Guid userId) =>
            await _context.UserInterests
                .Where(interest => interest.UserId == userId)
                .OrderBy(interest => interest.Topic.Name)
                .ThenBy(interest => interest.NewsTopicId)
                .Select(interest => new InterestTopicResponse
                {
                    Id = interest.NewsTopicId,
                    Name = interest.Topic.Name,
                    IsSelected = interest.IsSelected,
                })
                .ToListAsync();

        /// <inheritdoc/>
        public async Task<InternalResponse<bool>> CompleteAsync(
            UserEntity user,
            IReadOnlyCollection<Guid> topicIds)
        {
            if (topicIds.Count == 0)
                return CreatorResponse.BadRequest<bool>("Выберите хотя бы одну тему");

            // Внешний ключ и блокировка строк защищают выбор от удаления темы до фиксации.
            var interests = await _context.UserInterests
                .FromSql($"""SELECT * FROM "UserInterests" WHERE "UserId" = {user.Id} FOR UPDATE""")
                .ToListAsync();

            if (interests.Count == 0)
                return CreatorResponse.Conflict<bool>("Каталог тем пуст. Повторите вход позже");

            var selected = topicIds.ToHashSet();

            if (!selected.IsSubsetOf(interests.Select(interest => interest.NewsTopicId)))
                return CreatorResponse.BadRequest<bool>("Среди выбранных тем есть неизвестные");

            foreach (var interest in interests)
                interest.IsSelected = selected.Contains(interest.NewsTopicId);

            // Identity сохраняет изменения общего контекста и обновляет ConcurrencyStamp.
            user.OnboardingCompletedAt = _clock.GetUtcNow();
            var result = await _userManager.UpdateSecurityStampAsync(user);

            if (!result.Succeeded)
                return CreatorResponse.Conflict<bool>("Не удалось сохранить выбор. Повторите вход");

            return CreatorResponse.Ok(true);
        }
    }
}