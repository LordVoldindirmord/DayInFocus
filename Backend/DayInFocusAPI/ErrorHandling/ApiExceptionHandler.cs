using DayInFocus.Domain.ResponseModel;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.Options;
using MvcJsonOptions = Microsoft.AspNetCore.Mvc.JsonOptions;

namespace DayInFocusAPI.ErrorHandling
{
    public sealed class ApiExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<ApiExceptionHandler> _logger;
        private readonly IOptions<MvcJsonOptions> _jsonOptions;

        public ApiExceptionHandler(
            ILogger<ApiExceptionHandler> logger,
            IOptions<MvcJsonOptions> jsonOptions)
        {
            _logger = logger;
            _jsonOptions = jsonOptions;
        }

        /// <inheritdoc/>
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            // Начатый ответ и разрыв соединения обрабатывает стандартный middleware.
            if (httpContext.Response.HasStarted || httpContext.RequestAborted.IsCancellationRequested)
                return false;

            var statusCode = exception is BadHttpRequestException badRequest
                ? badRequest.StatusCode
                : StatusCodes.Status500InternalServerError;

            if (statusCode < 400 || statusCode > 599)
                statusCode = StatusCodes.Status500InternalServerError;

            // В .NET 10 диагностика обработанного исключения штатно подавлена: пишем его здесь один раз.
            if (!httpContext.Items.ContainsKey(exception))
                _logger.Log(
                    statusCode >= 500 ? LogLevel.Error : LogLevel.Information,
                    exception,
                    "Ошибка HTTP-запроса {RequestId}, статус {StatusCode}",
                    httpContext.TraceIdentifier,
                    statusCode
                );

            httpContext.Response.StatusCode = statusCode;
            await httpContext.Response.WriteAsJsonAsync(
                new ApiResponse<object>
                {
                    IsSuccess = false,
                    Description = statusCode >= 500
                        ? "Не удалось выполнить операцию. Попробуйте позже"
                        : "Сервер отклонил запрос. Проверьте его параметры и размер",
                },
                _jsonOptions.Value.JsonSerializerOptions,
                cancellationToken
            );

            return true;
        }
    }
}