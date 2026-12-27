using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Request.Common;
using DayInFocus.Domain.DTO.Request.Habits;
using DayInFocus.Domain.DTO.Response.Habits;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Auth.Interfaces;
using DayInFocus.Service.Common.Interfaces;
using DayInFocus.Service.Habits.Interfaces;

namespace DayInFocus.Service.Habits.Implementations
{
    public class HabitService : IHabitService
    {
        private readonly IHabitRepository _repository;
        private readonly ICurrentUserService _currentUser;
        private readonly TimeProvider _clock;
        private readonly IServiceExecutor _executor;

        public HabitService(
            IHabitRepository repository,
            ICurrentUserService currentUser,
            TimeProvider clock,
            IServiceExecutor executor)
        {
            _repository = repository;
            _currentUser = currentUser;
            _clock = clock;
            _executor = executor;
        }

        /// <inheritdoc/>
        public Task<InternalResponse<HabitsForDateResponse>> GetHabitsForDateAsync(
            SelectedDateQuery request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<HabitsForDateResponse>(
                async () =>
                {
                    var currentUserId = _currentUser.UserId;

                    if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
                        return CreatorResponse.Unauthorized<HabitsForDateResponse>("Пользователь не авторизован");

                    var userId = currentUserId.Value;

                    if (!request.Date.HasValue)
                        return CreatorResponse.BadRequest<HabitsForDateResponse>("Дата обязательна");

                    var date = request.Date.Value;

                    var habits = await _repository.GetHabitsForDateAsync(
                        userId,
                        date,
                        cancellationToken
                    );

                    return CreatorResponse.Ok(new HabitsForDateResponse
                    {
                        Date = date,
                        Habits = habits,
                    });
                },
                $"{nameof(HabitService)}.{nameof(GetHabitsForDateAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<HabitResponse>> CreateHabitAsync(
            CreateHabitRequest request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<HabitResponse>(
                async () =>
                {
                    var currentUserId = _currentUser.UserId;

                    if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
                        return CreatorResponse.Unauthorized<HabitResponse>("Пользователь не авторизован");

                    var userId = currentUserId.Value;
                    var name = request.Name?.Trim();

                    if (string.IsNullOrEmpty(name))
                        return CreatorResponse.BadRequest<HabitResponse>("Название привычки обязательно для заполнения");

                    if (name.Length > 100)
                        return CreatorResponse.BadRequest<HabitResponse>("Название привычки не должно превышать 100 символов");

                    var habit = new HabitEntity
                    {
                        Id = Guid.NewGuid(),
                        Name = name,
                        CreatedAt = _clock.GetEventTime(),
                        UserId = userId,
                    };

                    await _repository.CreateHabitAsync(
                        habit,
                        cancellationToken
                    );

                    return CreatorResponse.Created(
                        new HabitResponse
                        {
                            Id = habit.Id,
                            Name = habit.Name,
                            CreatedAt = habit.CreatedAt,
                        },
                        "Привычка создана"
                    );
                },
                $"{nameof(HabitService)}.{nameof(CreateHabitAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<HabitCompletionResponse>> SetCompletionAsync(
            Guid habitId,
            SetHabitCompletionRequest request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<HabitCompletionResponse>(
                async () =>
                {
                    var currentUserId = _currentUser.UserId;

                    if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
                        return CreatorResponse.Unauthorized<HabitCompletionResponse>("Пользователь не авторизован");

                    var userId = currentUserId.Value;

                    if (habitId == Guid.Empty)
                        return CreatorResponse.BadRequest<HabitCompletionResponse>("Идентификатор привычки должен быть непустым");

                    if (!request.Date.HasValue)
                        return CreatorResponse.BadRequest<HabitCompletionResponse>("Дата отметки обязательна");

                    if (!request.IsCompleted.HasValue)
                        return CreatorResponse.BadRequest<HabitCompletionResponse>("Признак выполнения обязателен");

                    var date = request.Date.Value;
                    var isCompleted = request.IsCompleted.Value;

                    var isOwned = await _repository.SetCompletionAsync(
                        userId,
                        habitId,
                        date,
                        isCompleted,
                        cancellationToken
                    );

                    if (!isOwned)
                        return CreatorResponse.NotFound<HabitCompletionResponse>("Привычка не найдена");

                    return CreatorResponse.Ok(
                        new HabitCompletionResponse
                        {
                            HabitId = habitId,
                            Date = date,
                            IsCompleted = isCompleted,
                        },
                        isCompleted ? "Привычка отмечена выполненной" : "Отметка привычки снята"
                    );
                },
                $"{nameof(HabitService)}.{nameof(SetCompletionAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<HabitHistoryResponse>> GetHistoryAsync(
            HabitHistoryQuery request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<HabitHistoryResponse>(
                async () =>
                {
                    var currentUserId = _currentUser.UserId;

                    if (!currentUserId.HasValue || currentUserId.Value == Guid.Empty)
                        return CreatorResponse.Unauthorized<HabitHistoryResponse>("Пользователь не авторизован");

                    var userId = currentUserId.Value;

                    if (!request.From.HasValue)
                        return CreatorResponse.BadRequest<HabitHistoryResponse>("Дата начала обязательна");

                    if (!request.To.HasValue)
                        return CreatorResponse.BadRequest<HabitHistoryResponse>("Дата окончания обязательна");

                    var from = request.From.Value;
                    var to = request.To.Value;

                    if (from > to)
                        return CreatorResponse.BadRequest<HabitHistoryResponse>("Дата начала не может быть позже даты окончания");

                    if (to.DayNumber - from.DayNumber + 1 > 366)
                        return CreatorResponse.BadRequest<HabitHistoryResponse>("Диапазон дат не может превышать 366 календарных дней");

                    var history = await _repository.GetHistoryAsync(
                        userId,
                        from,
                        to,
                        cancellationToken
                    );

                    return CreatorResponse.Ok(new HabitHistoryResponse
                    {
                        From = from,
                        To = to,
                        Habits = history.Habits,
                        Completions = history.Completions,
                    });
                },
                $"{nameof(HabitService)}.{nameof(GetHistoryAsync)}",
                cancellationToken
            );
    }
}