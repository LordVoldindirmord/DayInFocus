using DayInFocus.Domain.DTO.Response.News;

namespace DayInFocus.Service.News.Interfaces
{
    /// <summary>
    /// <b>ВНУТРЕННИЙ</b> сервис загрузки RSS-лент и предоставления офлайн-снимков новостей.
    /// </summary>
    /// <remarks>
    /// Отвечает за интервалы обновления, ограничение параллельности, загрузку RSS,
    /// сохранение публикаций и времени последнего успеха, а также за хранение состояния
    /// попыток обновления источников. <see cref="INewsService"/> вызывает
    /// <see cref="RefreshAsync"/> до открытия транзакции чтения и запрашивает
    /// <see cref="GetSamplesAsync"/> только для недоступного источника без сохраненных публикаций.
    /// </remarks>
    public interface INewsImporter
    {
        /// <summary>
        /// Обновляет настроенные RSS-источники с учетом интервалов и возвращает состояние каждого источника.
        /// </summary>
        /// <param name="cancellationToken">Токен отмены загрузки и связанных операций ввода-вывода.</param>
        /// <returns>
        /// Состояния всех настроенных источников. Успешное обновление даже с пустой лентой дает
        /// <see cref="DayInFocus.Domain.Enum.NewsSourceState.Available"/>; сбой одной ленты
        /// не скрывает остальные и дает <see cref="DayInFocus.Domain.Enum.NewsSourceState.Unavailable"/>.
        /// До первой завершенной попытки источник имеет состояние
        /// <see cref="DayInFocus.Domain.Enum.NewsSourceState.NotFetched"/>.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена через <paramref name="cancellationToken"/>.</exception>
        /// <exception cref="Exception">Необработанная ошибка обновления или чтения справочника источников.</exception>
        Task<NewsSourceStatusResponse[]> RefreshAsync(CancellationToken cancellationToken);

        /// <summary>
        /// Возвращает публикации офлайн-снимка реальных новостей для указанного источника.
        /// </summary>
        /// <param name="sourceId">Идентификатор недоступного источника без сохраненных публикаций.</param>
        /// <param name="cancellationToken">Отмена чтения файла.</param>
        /// <returns>
        /// Публикации снимка с режимом <see cref="DayInFocus.Domain.Enum.NewsDataMode.Sample"/>,
        /// <see cref="NewsItemResponse.CanRate"/> равным <c>false</c>,
        /// <see cref="NewsItemResponse.IsInteresting"/> равным <c>null</c> и стабильными
        /// идентификаторами из файла снимка. Пустой массив, если снимок для источника отсутствует.
        /// </returns>
        /// <exception cref="Exception">Необработанная ошибка чтения файла снимка.</exception>
        Task<NewsItemResponse[]> GetSamplesAsync(
            Guid sourceId,
            CancellationToken cancellationToken);
    }
}