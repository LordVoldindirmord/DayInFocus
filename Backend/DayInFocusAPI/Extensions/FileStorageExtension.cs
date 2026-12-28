using DayInFocus.DAL.Seeder;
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
        /// Раздавать файлы хранилища с известными MIME-типами по адресу /File.
        /// </summary>
        /// <param name="app">Приложение с настройкой пути FileStorage:RootPath.</param>
        /// <returns>Приложение с подключенной раздачей файлов.</returns>
        public static WebApplication UsePublicStorageFiles(this WebApplication app)
        {
            var storage = app.Services.GetRequiredService<TarotStorage>();

            var contentTypes = new FileExtensionContentTypeProvider();
            contentTypes.Mappings[".glb"] = "model/gltf-binary";

            var fileProvider = new PhysicalFileProvider(storage.RootPath);
            app.Lifetime.ApplicationStopped.Register(fileProvider.Dispose);

            // Сохраняем старые ссылки без публикации остальных файлов хранилища под вторым адресом.
            app.Use(async (context, next) =>
            {
                if (TarotStorage.IsLegacyPath(context.Request.Path.Value))
                    context.Request.Path = "/File" + context.Request.Path.Value;

                await next(context);
            });

            app.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = fileProvider,
                RequestPath = "/File",
                ContentTypeProvider = contentTypes,
            });

            return app;
        }
    }
}