using DayInFocus.Domain.DTO.Request.News;
using DayInFocus.Domain.DTO.Response.News;
using DayInFocus.Domain.Enum;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Auth.Interfaces;

namespace DayInFocus.Service.News.Interfaces
{
    /// <summary>
    /// Формирует персональную подборку новостей, сохраняет оценки публикаций и сбрасывает персонализацию.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Владелец данных определяется через <see cref="ICurrentUserService.UserId"/>.
    /// Чтение и запись ограничены владельцем в запросах к БД. Состояния источников и обновление
    /// RSS получает через <see cref="INewsImporter"/>.
    /// </para>
    /// <para>
    /// Балл публикации равен сумме бонуса выбранной темы 0.60 или 0 и поправки темы
    /// <c>0.10 * (положительные оценки - отрицательные оценки)</c>, ограниченной диапазоном
    /// от -0.50 до 0.50. Сортировка идет по баллу, затем по дате публикации с неизвестными
    /// датами в конце, затем по идентификатору; лимит применяется после сортировки.
    /// </para>
    /// <para>
    /// Оценка и сброс выполняются в транзакциях с блокировкой строки пользователя
    /// <c>AspNetUsers FOR UPDATE</c>, что сериализует изменения персонализации одного пользователя.
    /// </para>
    /// <para>При конфликте данных операция возвращает 409, при прочих сбоях 500.
    /// Отмена запроса передается вызывающему коду.</para>
    /// </remarks>
    public interface INewsService
    {
        /// <summary>
        /// Возвращает подборку публикаций, состояния источников и текущую персонализацию пользователя.
        /// </summary>
        /// <remarks>
        /// Сначала вызывает <see cref="INewsImporter.RefreshAsync"/> до открытия транзакции чтения.
        /// Сохраненные публикации успешно обновленного источника получают режим
        /// <see cref="NewsDataMode.Live"/>, а сохраненные публикации при сбое обновления
        /// получают режим <see cref="NewsDataMode.Cached"/>. Для недоступного источника
        /// без сохраненных публикаций запрашивает <see cref="INewsImporter.GetSamplesAsync"/> вне транзакции
        /// и возвращает снимок с режимом <see cref="NewsDataMode.Sample"/> без возможности оценки.
        /// Чтение подборки выполняется в согласованном снимке транзакции.
        /// </remarks>
        /// <param name="request">Лимит публикаций от 1 до 50; значение по умолчанию 20.</param>
        /// <param name="cancellationToken">Токен отмены операций ввода-вывода.</param>
        /// <returns>
        /// Код 200 с подборкой, состояниями источников и персонализацией. Код 400 при недопустимом лимите,
        /// 401 при отсутствии действительного идентификатора пользователя.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена через <paramref name="cancellationToken"/>.</exception>
        Task<InternalResponse<NewsFeedResponse>> GetFeedAsync(
            NewsFeedQuery request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Создает или обновляет оценку публикации и пересчитывает поправку темы по оценкам пользователя.
        /// </summary>
        /// <remarks>
        /// Тема определяется через источник публикации. Оценка и вес темы сохраняются в одной
        /// транзакции с блокировкой строки пользователя. Обновляется только столбец веса темы,
        /// поэтому параллельный выбор тем сохраняется независимо. Повторная оценка заменяет
        /// прежнее значение и учитывается в пересчете только новым значением.
        /// </remarks>
        /// <param name="articleId">Непустой идентификатор сохраненной публикации.</param>
        /// <param name="request">Обязательная оценка публикации.</param>
        /// <param name="cancellationToken">Токен отмены операций ввода-вывода.</param>
        /// <returns>
        /// Код 200 с сохраненной оценкой и темой с весом после пересчета. Код 400 при пустом
        /// идентификаторе или отсутствии оценки, 401 при отсутствии действительного идентификатора
        /// пользователя, 404 для неизвестной или несохраненной публикации.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена через <paramref name="cancellationToken"/>.</exception>
        Task<InternalResponse<NewsFeedbackResponse>> SetFeedbackAsync(
            Guid articleId,
            SetNewsFeedbackRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Удаляет все оценки пользователя и обнуляет веса всех его тем, сохраняя выбор тем.
        /// </summary>
        /// <remarks>
        /// Удаление оценок и обнуление весов выполняются в одной транзакции с блокировкой
        /// строки пользователя. Возвращает текущее состояние всего каталога тем с весами после сброса.
        /// </remarks>
        /// <param name="cancellationToken">Токен отмены операций ввода-вывода.</param>
        /// <returns>
        /// Код 200 с весами и выбором всех тем каталога. Код 401 при отсутствии действительного
        /// идентификатора пользователя.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена через <paramref name="cancellationToken"/>.</exception>
        Task<InternalResponse<NewsPersonalizationResponse>> ResetPersonalizationAsync(
            CancellationToken cancellationToken = default);
    }
}