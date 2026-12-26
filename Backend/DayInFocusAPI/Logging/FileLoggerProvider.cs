namespace DayInFocusAPI.Logging
{
    public sealed class FileLoggerProvider : ILoggerProvider, ISupportExternalScope
    {
        private readonly string _failPath;
        private readonly string _warnPath;
        private readonly Lock _writeLock = new();
        private IExternalScopeProvider _scopes = new LoggerExternalScopeProvider();

        public FileLoggerProvider(string directory)
        {
            Directory.CreateDirectory(directory);
            _failPath = InitializeFile(
                directory,
                "fail.txt"
            );
            _warnPath = InitializeFile(
                directory,
                "warn.txt"
            );
        }

        /// <inheritdoc/>
        public ILogger CreateLogger(string categoryName) =>
            new FileLogger(
                this,
                categoryName
            );

        /// <inheritdoc/>
        public void SetScopeProvider(IExternalScopeProvider scopeProvider) => _scopes = scopeProvider;

        /// <inheritdoc/>
        public void Dispose()
        {
            // Файлы закрываются после каждой записи.
        }

        internal IDisposable? PushScope<TState>(TState state) where TState : notnull => _scopes.Push(state);

        internal string? GetRequestId()
        {
            string? requestId = null;

            _scopes.ForEachScope<object?>(
                (scope, _) =>
                {
                    if (scope is not IEnumerable<KeyValuePair<string, object?>> values)
                        return;

                    foreach (var field in values)
                    {
                        if (field.Key == "RequestId" && field.Value is string id)
                            requestId = id;
                    }
                },
                null
            );

            return requestId;
        }

        internal void Write(
            LogLevel level,
            string entry)
        {
            var path = level == LogLevel.Warning ? _warnPath : _failPath;

            try
            {
                lock (_writeLock)
                {
                    File.AppendAllText(
                        path,
                        entry + Environment.NewLine
                    );
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // Не прерываем запрос и не вызываем ILogger рекурсивно при сбое диска.
                Console.Error.WriteLine($"Не удалось записать {Path.GetFileName(path)} ({exception.GetType().Name}).");
            }
        }

        /// <summary>
        /// Создать файл, если его нет, и проверить доступ на дозапись без очистки содержимого.
        /// </summary>
        /// <param name="directory">Каталог логов.</param>
        /// <param name="name">Имя файла.</param>
        /// <returns>Полный путь к подготовленному файлу.</returns>
        /// <exception cref="IOException">Не удалось открыть файл.</exception>
        /// <exception cref="UnauthorizedAccessException">Запись запрещена.</exception>
        private static string InitializeFile(
            string directory,
            string name)
        {
            var path = Path.Combine(
                directory,
                name
            );
            using var stream = File.Open(
                path,
                FileMode.Append,
                FileAccess.Write,
                FileShare.Read
            );

            return path;
        }
    }
}