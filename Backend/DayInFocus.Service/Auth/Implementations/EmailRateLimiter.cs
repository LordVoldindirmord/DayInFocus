using DayInFocus.Domain.InternalModel.Auth;
using DayInFocus.Service.Auth.Interfaces;
using Microsoft.Extensions.Options;

namespace DayInFocus.Service.Auth.Implementations
{
    public sealed class EmailRateLimiter : IEmailRateLimiter
    {
        private readonly object _gate = new();
        private readonly BoundedWindowRateLimiter _recipients;
        private readonly BoundedWindowRateLimiter _burst;
        private readonly BoundedWindowRateLimiter _long;

        public EmailRateLimiter(
            TimeProvider timeProvider,
            IOptions<EmailRateLimitOptions> options)
        {
            var settings = options.Value;
            _recipients = new BoundedWindowRateLimiter(
                timeProvider,
                TimeSpan.FromSeconds(settings.RecipientIntervalSeconds),
                1,
                settings.MaxTrackedRecipients
            );
            _burst = new BoundedWindowRateLimiter(
                timeProvider,
                TimeSpan.FromSeconds(settings.BurstWindowSeconds),
                settings.BurstLimit,
                1
            );
            _long = new BoundedWindowRateLimiter(
                timeProvider,
                TimeSpan.FromSeconds(settings.LongWindowSeconds),
                settings.LongLimit,
                1
            );
        }

        /// <inheritdoc/>
        public TimeSpan TryAcquire(string recipient)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(recipient);

            var key = recipient
                .Trim()
                .ToUpperInvariant();

            lock (_gate)
            {
                // Сначала проверяются все бюджеты: отказ не расходует остальные разрешения.
                var retryAfter = _recipients.GetRetryAfter(key);
                var burstRetryAfter = _burst.GetRetryAfter("smtp");
                var longRetryAfter = _long.GetRetryAfter("smtp");

                if (burstRetryAfter > retryAfter)
                    retryAfter = burstRetryAfter;

                if (longRetryAfter > retryAfter)
                    retryAfter = longRetryAfter;

                if (retryAfter > TimeSpan.Zero)
                    return retryAfter;

                _recipients.TryAcquire(key);
                _burst.TryAcquire("smtp");
                _long.TryAcquire("smtp");

                return TimeSpan.Zero;
            }
        }
    }
}