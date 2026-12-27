using DayInFocus.Domain.Entity;

namespace DayInFocus.DAL.Interfaces;

/// <summary>Справочник лент и атомарная запись успешно разобранного выпуска.</summary>
public interface INewsImportRepository
{
    /// <summary>Получает источники вместе со временем последней успешной загрузки.</summary>
    /// <param name="cancellationToken">Отмена запроса.</param>
    /// <returns>Источники без отслеживания, пустой массив при отсутствии настроек.</returns>
    Task<NewsSourceEntity[]> GetSourcesAsync(CancellationToken cancellationToken);

    /// <summary>Повторно проверяет метку конкретной ленты после ожидания очереди.</summary>
    /// <param name="sourceId">Идентификатор ленты.</param>
    /// <param name="cancellationToken">Отмена чтения.</param>
    /// <returns>Актуальное состояние источника.</returns>
    /// <exception cref="InvalidOperationException">Источник удален за время ожидания.</exception>
    Task<NewsSourceEntity> GetSourceAsync(
        Guid sourceId,
        CancellationToken cancellationToken);

    /// <summary>Сохраняет статьи и время успеха, сохраняя идентификаторы старых статей и оценки.</summary>
    /// <param name="source">Состояние источника перед HTTP-запросом.</param>
    /// <param name="articles">Проверенные публикации, в том числе пустой выпуск.</param>
    /// <param name="fetchedAt">Момент получения данных в UTC.</param>
    /// <param name="cancellationToken">Отмена транзакции.</param>
    /// <returns>Сохраненное время, в том числе при опережающем импорте другим процессом.</returns>
    Task<DateTimeOffset> SaveAsync(
        NewsSourceEntity source,
        IReadOnlyCollection<NewsArticleEntity> articles,
        DateTimeOffset fetchedAt,
        CancellationToken cancellationToken);
}