using DayInFocus.Domain.InternalModel.Auth;

namespace DayInFocus.Service.Auth.Implementations
{
    public sealed class BoundedWindowRateLimiter
    {
        private readonly object _gate = new();
        private readonly Dictionary<string, RateLimitCounter> _counters = new(StringComparer.Ordinal);
        private readonly Queue<string> _expirationOrder = new();
        private readonly TimeProvider _clock;
        private readonly TimeSpan _window;
        private readonly int _limit;
        private readonly int _capacity;

        public BoundedWindowRateLimiter(
            TimeProvider clock,
            TimeSpan window,
            int limit,
            int capacity)
        {
            ArgumentNullException.ThrowIfNull(clock);
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(
                window,
                TimeSpan.Zero
            );
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);

            _clock = clock;
            _window = window;
            _limit = limit;
            _capacity = capacity;
        }

        public TimeSpan TryAcquire(string key)
        {
            ValidateKey(key);

            lock (_gate)
            {
                var now = _clock.GetTimestamp();
                var retryAfter = GetRetryAfterCore(
                    key,
                    now
                );

                if (retryAfter > TimeSpan.Zero)
                    return retryAfter;

                if (!_counters.TryGetValue(
                    key,
                    out var counter
                ))
                {
                    counter = new RateLimitCounter { StartedAt = now };
                    _counters.Add(
                        key,
                        counter
                    );
                    _expirationOrder.Enqueue(key);
                }

                counter.Count++;

                return TimeSpan.Zero;
            }
        }

        public TimeSpan GetRetryAfter(string key)
        {
            ValidateKey(key);

            lock (_gate)
                return GetRetryAfterCore(
                    key,
                    _clock.GetTimestamp()
                );
        }

        /// <summary>
        /// Проверить бюджет и емкость, удаляя только истекшие окна в порядке их создания.
        /// Вызывать под блокировкой; очередь содержит ровно один ключ на запись.
        /// </summary>
        /// <param name="key">Ключ проверяемого счетчика.</param>
        /// <param name="now">Текущая монотонная отметка.</param>
        /// <returns>Ноль при наличии места и бюджета либо оставшееся ожидание.</returns>
        private TimeSpan GetRetryAfterCore(
            string key,
            long now)
        {
            while (_expirationOrder.TryPeek(out var expiredKey)
                && _clock.GetElapsedTime(
                    _counters[expiredKey].StartedAt,
                    now
                ) >= _window)
            {
                _expirationOrder.Dequeue();
                _counters.Remove(expiredKey);
            }

            if (_counters.TryGetValue(
                key,
                out var counter
            ))
                return counter.Count < _limit
                    ? TimeSpan.Zero
                    : _window - _clock.GetElapsedTime(
                        counter.StartedAt,
                        now
                    );

            // Действующие записи не вытесняются: смена ключа не восстанавливает бюджет.
            return _counters.Count < _capacity
                ? TimeSpan.Zero
                : _window - _clock.GetElapsedTime(
                    _counters[_expirationOrder.Peek()].StartedAt,
                    now
                );
        }

        /// <summary>
        /// Ограничить размер одного ключа независимо от источника вызова.
        /// </summary>
        /// <param name="key">Непустой ключ длиной не более 256 символов.</param>
        /// <exception cref="ArgumentException">Ключ пустой или слишком длинный.</exception>
        private static void ValidateKey(string key)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(key);

            if (key.Length > 256)
                throw new ArgumentException(
                    "Ключ ограничителя не должен превышать 256 символов",
                    nameof(key)
                );
        }
    }
}