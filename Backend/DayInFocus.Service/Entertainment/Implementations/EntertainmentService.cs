using System.Globalization;
using System.Security.Cryptography;
using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Request.Common;
using DayInFocus.Domain.DTO.Request.Entertainment;
using DayInFocus.Domain.DTO.Response.Entertainment;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Account.Implementations;
using DayInFocus.Service.Auth.Interfaces;
using DayInFocus.Service.Common.Interfaces;
using DayInFocus.Service.Entertainment.Interfaces;

namespace DayInFocus.Service.Entertainment.Implementations
{
    public sealed class EntertainmentService : IEntertainmentService
    {
        private readonly IServiceExecutor _executor;
        private readonly IEntertainmentRepository _entertainmentRepository;
        private readonly ICurrentUserService _currentUser;
        private readonly TimeProvider _clock;

        public EntertainmentService(
            IEntertainmentRepository entertainmentRepository,
            ICurrentUserService currentUser,
            TimeProvider clock,
            IServiceExecutor executor)
        {
            _entertainmentRepository = entertainmentRepository;
            _currentUser = currentUser;
            _clock = clock;
            _executor = executor;
        }

        /// <inheritdoc/>
        public Task<InternalResponse<DailyEntertainmentResponse>> GetDailyEntertainmentAsync(
            SelectedDateQuery query,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<DailyEntertainmentResponse>(
                async () =>
                {
                    var userId = GetOwnerId();

                    if (userId is not Guid ownerId)
                        return CreatorResponse.Unauthorized<DailyEntertainmentResponse>("Пользователь не авторизован");

                    if (query.Date is not DateOnly date)
                        return CreatorResponse.BadRequest<DailyEntertainmentResponse>("Укажите дату в формате yyyy-MM-dd");

                    var key = ownerId.ToString("N") + ":" + date.DayNumber.ToString(CultureInfo.InvariantCulture);
                    var dailyData = await _entertainmentRepository.GetOrCreateDailyInstallationAsync(
                        ownerId,
                        date,
                        count => GetStableIndex(
                            key,
                            count
                        ),
                        cancellationToken
                    );

                    if (dailyData == null)
                        return CreatorResponse.Conflict<DailyEntertainmentResponse>("Справочник ежедневных развлечений пуст. Попробуйте позже");

                    HoroscopeResponse? horoscope = null;

                    if (dailyData.BirthDate is DateOnly birthDate)
                    {
                        horoscope = GetHoroscope(
                            date,
                            birthDate,
                            dailyData.Horoscopes
                        );
                    }

                    return CreatorResponse.Ok(
                        new DailyEntertainmentResponse
                        {
                            Date = date,
                            Installation = dailyData.Installation,
                            Horoscope = horoscope,
                        },
                        "Ежедневные развлечения получены"
                    );
                },
                $"{nameof(EntertainmentService)}.{nameof(GetDailyEntertainmentAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<LastTarotDrawResponse>> GetLastTarotDrawAsync(
            SelectedDateQuery query,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<LastTarotDrawResponse>(
                async () =>
                {
                    var userId = GetOwnerId();

                    if (userId is not Guid ownerId)
                        return CreatorResponse.Unauthorized<LastTarotDrawResponse>("Пользователь не авторизован");

                    if (query.Date is not DateOnly date)
                        return CreatorResponse.BadRequest<LastTarotDrawResponse>("Укажите дату в формате yyyy-MM-dd");

                    var draw = await _entertainmentRepository.GetLastTarotDrawAsync(
                        ownerId,
                        date,
                        cancellationToken
                    );

                    return CreatorResponse.Ok(
                        new LastTarotDrawResponse
                        {
                            Date = date,
                            Draw = draw,
                        },
                        "Последнее вытягивание карты Таро получено"
                    );
                },
                $"{nameof(EntertainmentService)}.{nameof(GetLastTarotDrawAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<TarotDrawResponse>> DrawTarotAsync(
            DrawTarotRequest request,
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<TarotDrawResponse>(
                async () =>
                {
                    var userId = GetOwnerId();

                    if (userId is not Guid ownerId)
                        return CreatorResponse.Unauthorized<TarotDrawResponse>("Пользователь не авторизован");

                    if (request.Date is not DateOnly date)
                        return CreatorResponse.BadRequest<TarotDrawResponse>("Укажите дату в формате yyyy-MM-dd");

                    var drawId = Guid.NewGuid();
                    var drawnAt = _clock.GetEventTime();
                    var card = await _entertainmentRepository.CreateTarotDrawAsync(
                        drawId,
                        ownerId,
                        date,
                        drawnAt,
                        cancellationToken
                    );

                    if (card == null)
                        return CreatorResponse.Conflict<TarotDrawResponse>("Справочник карт Таро пуст. Попробуйте позже");

                    return CreatorResponse.Created(
                        new TarotDrawResponse
                        {
                            Id = drawId,
                            Date = date,
                            DrawnAt = drawnAt,
                            Card = card,
                            IsEntertainment = true,
                        },
                        "Карта Таро вытянута"
                    );
                },
                $"{nameof(EntertainmentService)}.{nameof(DrawTarotAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<LastDiceRollResponse>> GetLastDiceRollAsync(
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<LastDiceRollResponse>(
                async () =>
                {
                    var userId = GetOwnerId();

                    if (userId is not Guid ownerId)
                        return CreatorResponse.Unauthorized<LastDiceRollResponse>("Пользователь не авторизован");

                    var roll = await _entertainmentRepository.GetLastDiceRollAsync(
                        ownerId,
                        cancellationToken
                    );

                    return CreatorResponse.Ok(
                        new LastDiceRollResponse { Roll = roll },
                        "Последний бросок кубика получен"
                    );
                },
                $"{nameof(EntertainmentService)}.{nameof(GetLastDiceRollAsync)}",
                cancellationToken
            );

        /// <inheritdoc/>
        public Task<InternalResponse<DiceRollResponse>> RollDiceAsync(
            CancellationToken cancellationToken = default) =>
            _executor.ExecuteAsync<DiceRollResponse>(
                async () =>
                {
                    var userId = GetOwnerId();

                    if (userId is not Guid ownerId)
                        return CreatorResponse.Unauthorized<DiceRollResponse>("Пользователь не авторизован");

                    var rollId = Guid.NewGuid();
                    var value = RandomNumberGenerator.GetInt32(
                        1,
                        7
                    );
                    var rolledAt = _clock.GetEventTime();
                    await _entertainmentRepository.AddDiceRollAsync(
                        rollId,
                        value,
                        rolledAt,
                        ownerId,
                        cancellationToken
                    );

                    return CreatorResponse.Created(
                        new DiceRollResponse
                        {
                            Id = rollId,
                            Value = value,
                            RolledAt = rolledAt,
                        },
                        "Кубик брошен"
                    );
                },
                $"{nameof(EntertainmentService)}.{nameof(RollDiceAsync)}",
                cancellationToken
            );

        /// <summary>
        /// Получает идентификатор владельца из данных текущего пользователя.
        /// </summary>
        /// <returns>Идентификатор владельца либо <c>null</c>, если значение отсутствует или пусто.</returns>
        private Guid? GetOwnerId()
        {
            var userId = _currentUser.UserId;

            if (userId is Guid id && id != Guid.Empty)
                return id;

            return null;
        }

        /// <summary>
        /// Подбирает развлекательный гороскоп по дате и знаку зодиака.
        /// </summary>
        /// <param name="date">Календарная дата гороскопа.</param>
        /// <param name="birthDate">Дата рождения пользователя для расчета знака.</param>
        /// <param name="texts">Непустой упорядоченный набор гороскопов.</param>
        /// <returns>Стабильный текст гороскопа для даты и знака.</returns>
        private static HoroscopeResponse GetHoroscope(
            DateOnly date,
            DateOnly birthDate,
            string[] texts)
        {
            var zodiacSign = BirthDateCalculator.GetZodiacSign(birthDate);
            var index = (date.DayNumber + (int)zodiacSign) % texts.Length;

            return new HoroscopeResponse
            {
                ZodiacSign = zodiacSign,
                Text = texts[index],
                IsEntertainment = true,
            };
        }

        /// <summary>
        /// Вычисляет стабильный индекс в упорядоченном наборе по строковому ключу.
        /// </summary>
        /// <param name="key">Ключ выбора без учета текущей культуры.</param>
        /// <param name="count">Количество элементов набора, больше нуля.</param>
        /// <returns>Индекс от нуля до <paramref name="count"/> минус один.</returns>
        private static int GetStableIndex(
            string key,
            int count)
        {
            var hash = 2166136261u;

            foreach (var symbol in key)
            {
                hash ^= symbol;
                hash *= 16777619u;
            }

            return (int)(hash % (uint)count);
        }
    }
}