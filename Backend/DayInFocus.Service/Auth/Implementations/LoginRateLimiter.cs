using DayInFocus.Domain.InternalModel.Auth;
using DayInFocus.Service.Auth.Interfaces;
using Microsoft.Extensions.Options;

namespace DayInFocus.Service.Auth.Implementations
{
    public sealed class LoginRateLimiter : ILoginRateLimiter
    {
        private readonly BoundedWindowRateLimiter _limiter;

        public LoginRateLimiter(
            TimeProvider clock,
            IOptions<LoginRateLimitOptions> options)
        {
            var settings = options.Value;
            _limiter = new BoundedWindowRateLimiter(
                clock,
                TimeSpan.FromSeconds(settings.WindowSeconds),
                settings.AttemptLimit,
                settings.MaxTrackedAccounts
            );
        }

        /// <inheritdoc/>
        public TimeSpan TryAcquire(string identityKey) =>
            _limiter.TryAcquire(identityKey);
    }
}