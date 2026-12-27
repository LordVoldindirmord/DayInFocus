namespace DayInFocus.DAL.Seeder.Interfaces;

/// <summary>Начальное заполнение каталога новостей и связей аккаунтов с темами.</summary>
public interface INewsCatalogSeeder
{
    /// <summary>Добавляет только отсутствующие записи, сохраняя выбор и вес.</summary>
    /// <param name="cancellationToken">Отмена операции.</param>
    /// <returns>Задача сохранения каталога и связей в одной транзакции.</returns>
    /// <exception cref="InvalidDataException">Некорректный каталог.</exception>
    /// <exception cref="IOException">Ошибка чтения файла.</exception>
    /// <exception cref="OperationCanceledException">Запрошена отмена.</exception>
    /// <exception cref="InvalidOperationException">Ключи справочника противоречат данным БД.</exception>
    Task SeedAsync(CancellationToken cancellationToken = default);
}