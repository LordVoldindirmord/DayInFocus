using DayInFocus.Domain.DTO.Response.News;
using DayInFocus.Domain.InternalModel.News;

namespace DayInFocus.DAL.Interfaces
{
    /// <summary>
    /// Внутреннее хранилище новостной подборки, оценок и персонализации пользователя.
    /// </summary>
    /// <remarks>
    /// Каждый метод выполняет одну операцию целиком, включая необходимую транзакцию,
    /// и не возвращает <c>IQueryable</c> или сущности EF наружу. Бизнес-правила и
    /// формирование HTTP-ответов находятся в сервисе.
    /// </remarks>
    public interface INewsRepository
    {
        /// <summary>
        /// В согласованном снимке читает темы с выбором и весами пользователя, а также публикации
        /// указанных источников с оценками пользователя.
        /// </summary>
        /// <remarks>
        /// Для каждого источника возвращается не более <paramref name="limit"/> свежих публикаций
        /// с неизвестными датами в конце. Общая сортировка и итоговый лимит выполняются сервисом.
        /// </remarks>
        /// <param name="userId">Идентификатор владельца персонализации.</param>
        /// <param name="limit">Максимальное число свежих публикаций на один источник.</param>
        /// <param name="sourceIds">Идентификаторы источников для чтения публикаций.</param>
        /// <param name="cancellationToken">Токен отмены операций чтения.</param>
        /// <returns>Темы каталога с весами пользователя и публикации с его оценками.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Ошибка транзакции или чтения из БД.</exception>
        Task<NewsFeedData> GetFeedAsync(
            Guid userId,
            int limit,
            IReadOnlyCollection<Guid> sourceIds,
            CancellationToken cancellationToken);

        /// <summary>
        /// Создает или заменяет оценку публикации и пересчитывает вес темы в одной транзакции
        /// с блокировкой строки пользователя <c>AspNetUsers FOR UPDATE</c>.
        /// </summary>
        /// <remarks>
        /// Тема определяется через источник публикации. Вес темы рассчитывается переданным
        /// делегатом внутри транзакции по текущим оценкам пользователя. Обновляется только
        /// столбец веса темы, поэтому параллельный выбор тем сохраняется независимо.
        /// </remarks>
        /// <param name="userId">Идентификатор владельца оценки.</param>
        /// <param name="articleId">Идентификатор оцениваемой публикации.</param>
        /// <param name="isInteresting">Новая оценка публикации.</param>
        /// <param name="calculateWeight">Расчет веса темы по числу положительных и отрицательных оценок.</param>
        /// <param name="cancellationToken">Токен отмены операции записи.</param>
        /// <returns>
        /// Признаки наличия пользователя и публикации, а также тему с весом после пересчета
        /// при успешном сохранении.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Ошибка транзакции или записи в БД.</exception>
        Task<NewsFeedbackSaveResult> SetFeedbackAsync(
            Guid userId,
            Guid articleId,
            bool isInteresting,
            Func<int, int, decimal> calculateWeight,
            CancellationToken cancellationToken);

        /// <summary>
        /// Удаляет все оценки пользователя и обнуляет веса его тем в одной транзакции
        /// с блокировкой строки пользователя <c>AspNetUsers FOR UPDATE</c>, сохраняя выбор тем.
        /// </summary>
        /// <param name="userId">Идентификатор владельца персонализации.</param>
        /// <param name="cancellationToken">Токен отмены операции изменения.</param>
        /// <returns>
        /// Темы каталога с весами после сброса; <c>null</c>, если учетная запись пользователя
        /// отсутствует.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Ошибка транзакции или изменения данных в БД.</exception>
        Task<NewsTopicWeightResponse[]?> ResetPersonalizationAsync(
            Guid userId,
            CancellationToken cancellationToken);
    }
}