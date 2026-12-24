namespace DayInFocus.DAL.Seeder.Interfaces
{
    /// <summary>
    /// Запускает начальное заполнение базы данных при старте приложения.
    /// </summary>
    public interface ISeeder
    {
        /// <summary>
        /// Запускает сидеры для базы данных с уже созданной схемой.
        /// </summary>
        /// <returns>Задача, завершающаяся после выполнения всех сидеров.</returns>
        /// <exception cref="InvalidOperationException">В базе обнаружены лишние роли или Identity не смог создать роль.</exception>
        Task SeedAsync();
    }
}