namespace DayInFocus.DAL.Seeder.Interfaces;

/// <summary>Проверяет и дополняет каталоги ежедневных развлечений.</summary>
public interface IEntertainmentSeeder
{
    /// <summary>Загружает оба набора до начала общей транзакции.</summary>
    /// <param name="cancellationToken">Отмена чтения или записи.</param>
    /// <returns>Задача дополнения обоих каталогов.</returns>
    /// <exception cref="InvalidDataException">Некорректная запись или пустой каталог.</exception>
    /// <exception cref="IOException">Ошибка чтения файла.</exception>
    /// <exception cref="OperationCanceledException">Запрошена отмена.</exception>
    /// <exception cref="InvalidOperationException">Ключи справочника противоречат данным БД.</exception>
    Task SeedAsync(CancellationToken cancellationToken = default);
}