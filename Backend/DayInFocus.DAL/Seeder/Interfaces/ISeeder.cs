namespace DayInFocus.DAL.Seeder.Interfaces
{
    /// <summary>
    /// Запускает начальное заполнение базы данных при старте приложения.
    /// </summary>
    public interface ISeeder
    {
        /// <summary>
        /// Создает роли и заполняет пустой каталог тем после применения миграций.
        /// </summary>
        /// <returns>Задача, завершающаяся после выполнения всех сидеров.</returns>
        /// <exception cref="InvalidOperationException">В базе обнаружены лишние роли или Identity не смог создать роль.</exception>
        /// <exception cref="Exception">Ошибка чтения или сохранения начальных данных.</exception>
        Task SeedAsync();
    }
}