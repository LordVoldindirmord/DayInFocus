using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.Attributes;
using DayInFocus.Domain.DTO.Request.Account;
using DayInFocus.Domain.DTO.Response.Account;
using DayInFocus.Domain.InternalModel.Account;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Account.Interfaces;
using DayInFocus.Service.Auth.Interfaces;
using DayInFocus.Service.Common.Interfaces;

namespace DayInFocus.Service.Account.Implementations
{
    public sealed class AccountService : IAccountService
    {
        private static readonly TopicIdsAttribute TopicIds = new();

        private readonly IAccountRepository _accountRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly TimeProvider _clock;
        private readonly IServiceExecutor _executor;

        public AccountService(
            IAccountRepository accountRepository,
            ICurrentUserService currentUser,
            TimeProvider clock,
            IServiceExecutor executor)
        {
            _accountRepository = accountRepository;
            _currentUser = currentUser;
            _clock = clock;
            _executor = executor;
        }

        /// <inheritdoc/>
        public Task<InternalResponse<ProfileResponse>> GetProfileAsync(
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<ProfileResponse>(
                async () =>
                {
                    if (GetCurrentUserId() is not { } userId)
                        return CreatorResponse.Unauthorized<ProfileResponse>("Пользователь не авторизован");

                    var profile = await _accountRepository.GetProfileAsync(
                        userId,
                        cancellationToken
                    );

                    if (profile == null)
                        return CreatorResponse.Unauthorized<ProfileResponse>("Пользователь не найден");

                    var today = GetToday();

                    return CreatorResponse.Ok(
                        CreateProfileResponse(
                            profile,
                            today
                        )
                    );
                },
                $"{nameof(AccountService)}.{nameof(GetProfileAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<ProfileResponse>> UpdateBirthDateAsync(
            UpdateBirthDateRequest request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<ProfileResponse>(
                async () =>
                {
                    if (GetCurrentUserId() is not { } userId)
                        return CreatorResponse.Unauthorized<ProfileResponse>("Пользователь не авторизован");

                    if (request.BirthDate is not { } birthDate)
                        return CreatorResponse.BadRequest<ProfileResponse>("Укажите дату рождения");

                    var today = GetToday();

                    if (birthDate > today)
                        return CreatorResponse.BadRequest<ProfileResponse>("Дата рождения не может быть в будущем");

                    if (birthDate > today.AddYears(-6))
                        return CreatorResponse.BadRequest<ProfileResponse>("Возраст должен быть не меньше шести лет");

                    var profile = await _accountRepository.UpdateBirthDateAsync(
                        userId,
                        birthDate,
                        cancellationToken
                    );

                    if (profile == null)
                        return CreatorResponse.Unauthorized<ProfileResponse>("Пользователь не найден");

                    return CreatorResponse.Ok(
                        CreateProfileResponse(
                            profile,
                            today
                        )
                    );
                },
                $"{nameof(AccountService)}.{nameof(UpdateBirthDateAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<ProfileResponse>> UpdateInterestsAsync(
            UpdateInterestsRequest request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<ProfileResponse>(
                async () =>
                {
                    if (GetCurrentUserId() is not { } userId)
                        return CreatorResponse.Unauthorized<ProfileResponse>("Пользователь не авторизован");

                    if (request.TopicIds is not { } selectedIds || !TopicIds.IsValid(selectedIds))
                        return CreatorResponse.BadRequest<ProfileResponse>("Укажите от 1 до 100 уникальных непустых идентификаторов тем");

                    var today = GetToday();
                    var result = await _accountRepository.UpdateInterestsAsync(
                        userId,
                        selectedIds,
                        cancellationToken
                    );

                    if (!result.AccountExists)
                        return CreatorResponse.Unauthorized<ProfileResponse>("Пользователь не найден");

                    if (!result.AllTopicsExist)
                        return CreatorResponse.BadRequest<ProfileResponse>("Среди выбранных тем есть неизвестные");

                    if (result.UpdatedProfile is not { } profile)
                        return CreatorResponse.InternalError<ProfileResponse>("Не удалось получить профиль");

                    return CreatorResponse.Ok(
                        CreateProfileResponse(
                            profile,
                            today
                        )
                    );
                },
                $"{nameof(AccountService)}.{nameof(UpdateInterestsAsync)}",
                cancellationToken
            );

        /// <summary>
        /// Возвращает действительный идентификатор текущего пользователя.
        /// </summary>
        /// <returns>Идентификатор либо <c>null</c>, если он отсутствует или равен <see cref="Guid.Empty"/>.</returns>
        private Guid? GetCurrentUserId()
        {
            var userId = _currentUser.UserId;

            return userId is null || userId == Guid.Empty ? null : userId;
        }

        /// <summary>
        /// Возвращает текущую календарную дату в UTC из общего источника времени.
        /// </summary>
        /// <returns>Дата без времени, согласованная с остальными проверками запроса.</returns>
        private DateOnly GetToday() =>
            DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);

        /// <summary>
        /// Собирает профиль из данных репозитория и текущей даты.
        /// </summary>
        /// <param name="profile">Данные профиля с каталогом тем.</param>
        /// <param name="today">Единая календарная дата расчета возраста.</param>
        /// <returns>Профиль с <c>null</c> в дате, возрасте и знаке зодиака при отсутствии даты рождения.</returns>
        private static ProfileResponse CreateProfileResponse(
            AccountProfileData profile,
            DateOnly today)
        {
            if (profile.BirthDate is not { } birthDate)
            {
                return new ProfileResponse
                {
                    BirthDate = null,
                    Age = null,
                    ZodiacSign = null,
                    Topics = profile.Topics,
                };
            }

            return new ProfileResponse
            {
                BirthDate = birthDate,
                Age = BirthDateCalculator.GetAge(
                    birthDate,
                    today
                ),
                ZodiacSign = BirthDateCalculator.GetZodiacSign(birthDate),
                Topics = profile.Topics,
            };
        }
    }
}