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
        /// <param name="cancellationToken">Отмена заполнения.</param>
        /// <returns>Задача, завершающаяся после выполнения всех сидеров.</returns>
        /// <exception cref="InvalidOperationException">В базе обнаружены лишние роли или Identity не смог создать роль.</exception>
        /// <exception cref="InvalidDataException">Некорректный файл справочника.</exception>
        /// <exception cref="IOException">Невозможно прочитать обязательный файл.</exception>
        Task SeedAsync(CancellationToken cancellationToken = default);
    }
}