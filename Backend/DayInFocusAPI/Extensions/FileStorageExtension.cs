using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace DayInFocusAPI.Extensions
{
    /// <summary>
    /// Настройка публичной раздачи файлов из отдельного хранилища.
    /// </summary>
    public static class FileStorageExtension
    {
        /// <summary>
        /// Создать каталог хранилища и раздавать его файлы с известными MIME-типами по адресу /File.
        /// </summary>
        /// <param name="app">Приложение с настройкой пути FileStorage:RootPath.</param>
        /// <returns>Приложение с подключенной раздачей файлов.</returns>
        /// <exception cref="ArgumentException">Путь хранилища имеет недопустимый формат.</exception>
        /// <exception cref="IOException">Не удалось создать каталог хранилища.</exception>
        /// <exception cref="UnauthorizedAccessException">Нет доступа к каталогу хранилища.</exception>
        public static WebApplication UsePublicStorageFiles(this WebApplication app)
        {
            var rootPath = GetRootPath(
                app.Configuration,
                app.Environment
            );
            Directory.CreateDirectory(rootPath);

            var contentTypes = new FileExtensionContentTypeProvider();
            contentTypes.Mappings[".glb"] = "model/gltf-binary";

            var fileProvider = new PhysicalFileProvider(rootPath);
            app.Lifetime.ApplicationStopped.Register(fileProvider.Dispose);

            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = fileProvider,
                RequestPath = "/File",
                ContentTypeProvider = contentTypes,
            });

            return app;
        }

        /// <summary>
        /// Разрешить путь хранилища относительно корневой папки API.
        /// </summary>
        /// <param name="configuration">Настройки пути хранилища. По умолчанию используется ../File.</param>
        /// <param name="environment">Окружение с корневой папкой API.</param>
        /// <returns>Абсолютный путь к хранилищу.</returns>
        /// <exception cref="ArgumentException">Путь хранилища имеет недопустимый формат.</exception>
        private static string GetRootPath(
            IConfiguration configuration,
            IHostEnvironment environment) =>
                Path.GetFullPath(
                    configuration["FileStorage:RootPath"] ?? "../File",
                    environment.ContentRootPath
                );
    }
}