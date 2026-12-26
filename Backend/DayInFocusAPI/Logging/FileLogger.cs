using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DayInFocusAPI.Logging
{
    internal sealed class FileLogger(
        FileLoggerProvider provider,
        string category) : ILogger
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        private static readonly Regex SensitiveText = new(
            @"(?:password|passwd|pwd|token|secret|authorization|cookie|api[_-]?key|connection\s*string|host|server|data source|(?:request\s*)?body|database|user\s*id|username|пароль|токен)[""']?\s*[:=]|\bBearer\s+|://[^/\s]+@",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.NonBacktracking
        );

        /// <inheritdoc/>
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull =>
            provider.PushScope(state);

        /// <inheritdoc/>
        public bool IsEnabled(LogLevel logLevel) =>
            logLevel is LogLevel.Warning or LogLevel.Error or LogLevel.Critical;

        /// <inheritdoc/>
        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel))
                return;

            var entry = new
            {
                Timestamp = DateTimeOffset.Now,
                Level = logLevel.ToString(),
                Source = category,
                EventId = eventId.Id,
                RequestId = provider.GetRequestId(),
                Message = GetMessage(state),
                Exception = exception == null ? null : GetExceptionDetails(exception),
            };

            provider.Write(
                logLevel,
                JsonSerializer.Serialize(
                    entry,
                    JsonOptions
                )
            );
        }

        /// <summary>
        /// Сохранить шаблон с безопасными параметрами без SQL, значений сессии и содержимого запроса.
        /// </summary>
        /// <typeparam name="TState">Тип данных события ILogger.</typeparam>
        /// <param name="state">Исходное событие до форматирования.</param>
        /// <returns>Сообщение для файла или отметка о скрытом тексте.</returns>
        private static string GetMessage<TState>(TState state)
        {
            const string hidden = "[Содержимое события скрыто]";

            if (state is string message)
                return SensitiveText.IsMatch(message) ? hidden : message;

            if (state is not IReadOnlyList<KeyValuePair<string, object?>> fields)
                return hidden;

            var template = fields
                .FirstOrDefault(field => field.Key == "{OriginalFormat}")
                .Value as string;

            if (template == null)
                return hidden;

            foreach (var field in fields)
            {
                if (field.Key is "Operation" or "OperationName" or "StatusCode" or "RetryAfterSeconds" or "RequestId")
                {
                    template = template.Replace(
                        "{" + field.Key + "}",
                        field.Value?.ToString()
                    );
                }
            }

            return SensitiveText.IsMatch(template) ? hidden : template;
        }

        /// <summary>
        /// Собрать типы и стеки исключений без сообщения драйвера или пользовательских данных.
        /// </summary>
        /// <param name="exception">Исключение события, включая вложенные причины.</param>
        /// <returns>Тип и стек для каждого уровня цепочки.</returns>
        private static IEnumerable<string> GetExceptionDetails(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
                yield return $"{current.GetType().FullName}{Environment.NewLine}{current.StackTrace}";
        }
    }
}