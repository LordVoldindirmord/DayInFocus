using DayInFocus.DAL.Seeder.Interfaces;
using DayInFocusAPI.Logging;

namespace DayInFocusAPI.Extensions
{
    /// <summary>
    /// Подключение файловых логов на весь срок работы приложения, включая его подготовку.
    /// </summary>
    public static class FileLoggingExtension
    {
        extension(WebApplication)
        {
            /// <summary>
            /// Подключить файловый провайдер до регистрации сервисов и запустить сервер.
            /// Сбои подготовки приложения записываются с уровнем Critical и передаются вызывающему коду.
            /// </summary>
            /// <param name="args">Аргументы командной строки сервера.</param>
            /// <param name="buildApplication">Регистрация сервисов, сборка и настройка приложения до запуска.</param>
            /// <returns>Задача, завершающаяся после остановки сервера.</returns>
            /// <exception cref="IOException">Не удалось создать каталог или открыть файлы логов.</exception>
            /// <exception cref="UnauthorizedAccessException">Нет доступа к каталогу или файлам логов.</exception>
            /// <exception cref="Exception">Ошибка подготовки или запуска приложения.</exception>
            public static async Task RunWithFileLoggingAsync(
                string[] args,
                Func<WebApplicationBuilder, Task<WebApplication>> buildApplication)
            {
                var builder = WebApplication.CreateBuilder(new WebApplicationOptions
                {
                    Args = args,
                    ContentRootPath = GetApplicationRoot(args),
                });

                var directory = Path.GetFullPath(
                    builder.Configuration["Logging:File:Directory"] ?? "../Logs",
                    builder.Environment.ContentRootPath
                );
                using var fileLogs = new FileLoggerProvider(directory);
                builder.Logging.AddProvider(fileLogs);

                WebApplication app;

                try
                {
                    app = await buildApplication(builder);
                }
                catch (Exception exception) when (exception is not HostAbortedException)
                {
                    // До завершения сборки приложения фабрика ILogger может быть еще недоступна.
                    fileLogs
                        .CreateLogger(nameof(Program))
                        .LogCritical(
                            exception,
                            "Не удалось запустить сервер DayInFocus при выполнении операции {OperationName}",
                            exception.Data[nameof(ISeeder)] as string ?? nameof(Program)
                        );

                    throw;
                }

                // После сборки хост сам регистрирует ошибки запуска через ILogger.
                await app.RunAsync();
            }
        }

        /// <summary>
        /// Найти корень проекта для запуска из bin или использовать каталог опубликованного приложения.
        /// </summary>
        /// <param name="args">Аргументы командной строки сервера.</param>
        /// <returns>Абсолютный путь или null, если корень явно задан в параметрах хоста.</returns>
        private static string? GetApplicationRoot(string[] args)
        {
            if (Environment.GetEnvironmentVariable("ASPNETCORE_CONTENTROOT") != null
                || Environment.GetEnvironmentVariable("DOTNET_CONTENTROOT") != null
                || args.Any(arg => arg.Equals(
                    "--contentRoot",
                    StringComparison.OrdinalIgnoreCase
                ) || arg.StartsWith(
                    "--contentRoot=",
                    StringComparison.OrdinalIgnoreCase
                )))
                return null;

            // Публикация внутри bin также должна использовать свою копию ресурсов.
            if (File.Exists(Path.Combine(
                AppContext.BaseDirectory,
                "wwwroot/tarot/cards.json"
            )))
                return AppContext.BaseDirectory;

            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory != null; directory = directory.Parent)
            {
                var project = Path.Combine(
                    directory.FullName,
                    "DayInFocusAPI.csproj"
                );

                if (File.Exists(project))
                    return directory.FullName;
            }

            return AppContext.BaseDirectory;
        }
    }
}