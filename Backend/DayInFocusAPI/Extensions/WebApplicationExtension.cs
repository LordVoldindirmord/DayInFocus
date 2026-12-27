using DayInFocus.DAL.Seeder.Interfaces;

namespace DayInFocusAPI.Extensions
{
    public static class WebApplicationExtension
    {
        /// <summary>
        /// Запускает сидеры в области DI после подготовки схемы базы данных.
        /// </summary>
        /// <param name="app">Приложение с зарегистрированным сидером.</param>
        /// <returns>Задача, завершающаяся после заполнения базы данных.</returns>
        /// <exception cref="InvalidOperationException">Сидер не зарегистрирован или не смог заполнить роли.</exception>
        public static async Task SeedDatabaseAsync(this WebApplication app)
        {
            await using var scope = app.Services.CreateAsyncScope();
            var seeder = scope.ServiceProvider.GetRequiredService<ISeeder>();

            await seeder.SeedAsync(app.Lifetime.ApplicationStopping);
        }
    }
}