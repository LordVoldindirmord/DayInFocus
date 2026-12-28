namespace DayInFocus.DAL.Seeder.Interfaces;

/// <summary>Проверяет локальный каталог и дополняет колоду без замены существующих карт.</summary>
public interface ITarotCardSeeder
{
    /// <summary>Проверяет всю поставку, устанавливает отсутствующие изображения без замены файлов.
    /// В одной транзакции добавляет недостающие карты и исправляет известные старые URL.</summary>
    /// <param name="cancellationToken">Отмена загрузки или записи.</param>
    /// <returns>Задача заполнения справочника.</returns>
    /// <exception cref="InvalidDataException">Ошибка содержимого каталога или пути к изображению.</exception>
    /// <exception cref="IOException">Невозможно прочитать каталог.</exception>
    /// <exception cref="OperationCanceledException">Запрошена отмена.</exception>
    /// <exception cref="InvalidOperationException">Ключи справочника противоречат данным БД.</exception>
    Task SeedAsync(CancellationToken cancellationToken = default);
}