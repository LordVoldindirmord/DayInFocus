using DayInFocus.DAL.Interfaces;
using DayInFocus.DAL.Seeder.Interfaces;

namespace DayInFocusAPI.Extensions
{
    public static class WebApplicationExtension
    {
        /// <summary>
        /// Перед сидерами применяет миграции по настройке Database:ApplyMigrations, по умолчанию только в Development.
        /// </summary>
        /// <param name="app">Приложение с зарегистрированным сидером.</param>
        /// <returns>Задача, завершающаяся после заполнения базы данных.</returns>
        /// <exception cref="InvalidOperationException">Сидер не зарегистрирован или не смог заполнить роли.</exception>
        public static async Task SeedDatabaseAsync(this WebApplication app)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var cancellationToken = app.Lifetime.ApplicationStopping;
            var migrate = app.Configuration.GetValue(
                "Database:ApplyMigrations",
                app.Environment.IsDevelopment()
            );

            if (migrate)
                await scope.ServiceProvider
                    .GetRequiredService<ISeedRepository>()
                    .MigrateAsync(cancellationToken);

            var seeder = scope.ServiceProvider.GetRequiredService<ISeeder>();

            await seeder.SeedAsync(cancellationToken);
        }
    }
}