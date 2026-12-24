using System.Globalization;
using DayInFocus.Domain.ResponseModel;

namespace DayInFocusAPI.RateLimiting
{
    public sealed class AuthRateLimitMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly AuthRequestRateLimiter _limiter;

        public AuthRateLimitMiddleware(
            RequestDelegate next,
            AuthRequestRateLimiter limiter)
        {
            _next = next;
            _limiter = limiter;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var endpoint = context.GetEndpoint();
            var policy = endpoint?.Metadata.GetMetadata<AuthRateLimitAttribute>();

            if (policy == null)
            {
                await _next(context);

                return;
            }

            // Произвольные X-Forwarded-For не используются. Без IP применяется один общий ключ.
            var address = context.Connection.RemoteIpAddress;
            var normalizedAddress = address?.MapToIPv6();
            var source = normalizedAddress?.ToString() ?? "unknown";
            var retryAfter = _limiter.TryEnter(
                policy.Kind,
                source
            );

            if (retryAfter > TimeSpan.Zero)
            {
                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                var seconds = (int)Math.Ceiling(retryAfter.TotalSeconds);
                context.Response.Headers.RetryAfter = seconds.ToString(CultureInfo.InvariantCulture);
                await context.Response.WriteAsJsonAsync(
                    new ApiResponse<object>
                    {
                        IsSuccess = false,
                        Description = "Слишком много запросов. Повторите позже",
                    },
                    context.RequestAborted
                );

                return;
            }

            try
            {
                await _next(context);
            }
            finally
            {
                _limiter.Exit();
            }
        }
    }
}