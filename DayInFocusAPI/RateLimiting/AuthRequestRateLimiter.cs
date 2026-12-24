using DayInFocus.Domain.Enum;
using DayInFocus.Domain.InternalModel.Auth;
using DayInFocus.Service.Auth.Implementations;
using Microsoft.Extensions.Options;

namespace DayInFocusAPI.RateLimiting
{
    public sealed class AuthRequestRateLimiter
    {
        private readonly object _gate = new();
        private readonly Dictionary<AuthRequestKind, BoundedWindowRateLimiter> _groups;
        private readonly BoundedWindowRateLimiter _global;
        private readonly int _maximumConcurrent;
        private int _active;

        public AuthRequestRateLimiter(
            TimeProvider clock,
            IOptions<AuthRequestRateLimitOptions> options)
        {
            var settings = options.Value;
            var window = TimeSpan.FromSeconds(settings.WindowSeconds);
            _maximumConcurrent = settings.ConcurrentRequests;
            _groups = new Dictionary<AuthRequestKind, BoundedWindowRateLimiter>
            {
                [AuthRequestKind.Login] = new(
                    clock,
                    window,
                    settings.LoginLimit,
                    settings.MaxTrackedIps
                ),
                [AuthRequestKind.Registration] = new(
                    clock,
                    window,
                    settings.RegistrationLimit,
                    settings.MaxTrackedIps
                ),
                [AuthRequestKind.Email] = new(
                    clock,
                    window,
                    settings.EmailLimit,
                    settings.MaxTrackedIps
                ),
                [AuthRequestKind.Token] = new(
                    clock,
                    window,
                    settings.TokenLimit,
                    settings.MaxTrackedIps
                ),
            };
            _global = new BoundedWindowRateLimiter(
                clock,
                window,
                settings.GlobalLimit,
                1
            );
        }

        public TimeSpan TryEnter(
            AuthRequestKind kind,
            string source)
        {
            lock (_gate)
            {
                if (_active >= _maximumConcurrent)
                    return TimeSpan.FromSeconds(1);

                var group = _groups[kind];
                var retryAfter = group.GetRetryAfter(source);
                var globalRetryAfter = _global.GetRetryAfter("auth");

                if (globalRetryAfter > retryAfter)
                    retryAfter = globalRetryAfter;

                if (retryAfter > TimeSpan.Zero)
                    return retryAfter;

                group.TryAcquire(source);
                _global.TryAcquire("auth");
                _active++;

                return TimeSpan.Zero;
            }
        }

        public void Exit()
        {
            lock (_gate)
                _active--;
        }
    }
}