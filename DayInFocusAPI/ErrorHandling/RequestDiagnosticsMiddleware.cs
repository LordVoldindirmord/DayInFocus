namespace DayInFocusAPI.ErrorHandling
{
    public sealed class RequestDiagnosticsMiddleware
    {
        public const string REQUEST_ID_HEADER = "X-Request-ID";

        private readonly RequestDelegate _next;
        private readonly ILogger<RequestDiagnosticsMiddleware> _logger;

        public RequestDiagnosticsMiddleware(
            RequestDelegate next,
            ILogger<RequestDiagnosticsMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Используется серверный Id, без копирования пользовательских заголовков или query string.
            var requestId = context.TraceIdentifier;
            context.Response.OnStarting(() =>
            {
                context.Response.Headers[REQUEST_ID_HEADER] = requestId;

                return Task.CompletedTask;
            });

            using var scope = _logger.BeginScope(new Dictionary<string, object>
            {
                ["RequestId"] = requestId,
            });

            await _next(context);
        }
    }
}