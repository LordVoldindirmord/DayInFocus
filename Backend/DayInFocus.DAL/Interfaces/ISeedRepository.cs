using DayInFocus.Domain.InternalModel.Seed;
using DayInFocus.Domain.InternalModel.Tarot;

namespace DayInFocus.DAL.Interfaces;

/// <summary>Атомарное дополнение справочников при одновременном запуске экземпляров API.</summary>
public interface ISeedRepository
{
    /// <summary>Последовательно применяет миграции EF Core даже при одновременном первом запуске.</summary>
    /// <param name="cancellationToken">Отмена ожидания или применения миграций.</param>
    /// <returns>Задача подготовки схемы существующей базы данных.</returns>
    /// <exception cref="OperationCanceledException">Запрошена отмена.</exception>
    /// <exception cref="System.Data.Common.DbException">Не удалось подключиться или выполнить миграцию.</exception>
    Task MigrateAsync(CancellationToken cancellationToken);

    /// <summary>Проверяет допустимые роли и сохраняет недостающие через Identity.</summary>
    /// <param name="roles">Полный набор разрешенных ролей.</param>
    /// <param name="cancellationToken">Отмена операции.</param>
    /// <returns>Задача проверки и заполнения.</returns>
    /// <exception cref="InvalidOperationException">Найдена лишняя роль или Identity отклонил создание.</exception>
    Task EnsureRolesAsync(
        IReadOnlyCollection<RoleDefinition> roles,
        CancellationToken cancellationToken);

    /// <summary>Добавляет недостающие варианты установок и гороскопов в общей транзакции.</summary>
    /// <param name="catalog">Проверенные тексты с постоянными ключами.</param>
    /// <param name="cancellationToken">Отмена операции.</param>
    /// <returns>Задача дополнения справочников без изменения выданных установок.</returns>
    Task AddEntertainmentAsync(
        EntertainmentCatalog catalog,
        CancellationToken cancellationToken);

    /// <summary>Добавляет недостающие карты и заменяет только точные пары старого URL и UUID штатной колоды.</summary>
    /// <param name="cards">Проверенный локальный каталог.</param>
    /// <param name="cancellationToken">Отмена записи.</param>
    /// <returns>Задача сохранения всех недостающих карт.</returns>
    /// <exception cref="InvalidOperationException">Имя или URL новой карты заняты другой картой.</exception>
    Task AddCardsAsync(
        IReadOnlyCollection<TarotCardDefinition> cards,
        CancellationToken cancellationToken);

    /// <summary>Добавляет темы, источники и отсутствующие связи со всеми аккаунтами.</summary>
    /// <param name="catalog">Темы и соответствующие RSS-ленты.</param>
    /// <param name="cancellationToken">Отмена записи.</param>
    /// <returns>Задача сохранения без замены выбора и весов.</returns>
    Task AddCatalogAsync(
        NewsCatalog catalog,
        CancellationToken cancellationToken);
}