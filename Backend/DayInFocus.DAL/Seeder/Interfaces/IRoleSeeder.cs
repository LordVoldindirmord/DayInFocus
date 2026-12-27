namespace DayInFocus.DAL.Seeder.Interfaces
{
    /// <summary>
    /// Проверяет и заполняет набор ролей ASP.NET Core Identity.
    /// </summary>
    public interface IRoleSeeder
    {
        /// <summary>
        /// Проверяет, что в базе есть только допустимые роли, и создает недостающие.
        /// </summary>
        /// <param name="cancellationToken">Отмена загрузки и записи.</param>
        /// <returns>Задача, завершающаяся после проверки и создания ролей.</returns>
        /// <exception cref="InvalidOperationException">В базе обнаружены лишние роли или Identity не смог создать роль.</exception>
        /// <exception cref="InvalidDataException">Некорректный каталог.</exception>
        /// <exception cref="IOException">Ошибка чтения файла.</exception>
        /// <exception cref="OperationCanceledException">Запрошена отмена.</exception>
        Task SeedRoleAsync(CancellationToken cancellationToken = default);
    }
}