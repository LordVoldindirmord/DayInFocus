using DayInFocus.Domain.DTO.Request.Common;
using DayInFocus.Domain.DTO.Request.Entertainment;
using DayInFocus.Domain.DTO.Response.Entertainment;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Auth.Interfaces;

namespace DayInFocus.Service.Entertainment.Interfaces
{
    /// <summary>
    /// Сервис развлекательных материалов пользователя: ежедневной установки, гороскопа,
    /// вытягивания карт Таро и бросков кубика.
    /// </summary>
    /// <remarks>
    /// Владелец определяется по <see cref="ICurrentUserService.UserId"/>. Если идентификатор
    /// отсутствует или равен <see cref="Guid.Empty"/>, операции возвращают 401. Все операции
    /// возвращают обернутый результат <see cref="InternalResponse{T}"/>. Ежедневная установка
    /// сохраняется при первом обращении к дате, результаты Таро и кубика сохраняются при
    /// каждом создании. Даты передаются без времени в формате <c>yyyy-MM-dd</c>,
    /// моменты событий возвращаются в UTC.
    /// <para>При конфликте данных операция возвращает 409, при прочих сбоях 500.
    /// Отмена запроса передается вызывающему коду.</para>
    /// </remarks>
    public interface IEntertainmentService
    {
        /// <summary>
        /// Возвращает ежедневную установку и развлекательный гороскоп на выбранную дату.
        /// </summary>
        /// <remarks>
        /// Фразы и гороскопы читаются из БД. При первом обращении к дате подбирает фразу с учетом
        /// пользователя и даты и атомарно сохраняет ее по ключу <c>(UserId, Date)</c>.
        /// При параллельном открытии одной даты оба запроса получают фактически сохраненную
        /// установку. Гороскоп рассчитывается по дате рождения; без нее возвращается <c>null</c>.
        /// </remarks>
        /// <param name="query">Дата запроса в формате <c>yyyy-MM-dd</c>.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с установкой и, при наличии даты рождения, гороскопом.
        /// Код 400 при отсутствии или некорректной дате, 401 при отсутствии действительного
        /// идентификатора текущего пользователя, 409 при пустом необходимом каталоге.
        /// </returns>
        /// <exception cref="OperationCanceledException">Запрос отменен.</exception>
        Task<InternalResponse<DailyEntertainmentResponse>> GetDailyEntertainmentAsync(
            SelectedDateQuery query,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Возвращает последнее вытягивание карты Таро пользователя за выбранную дату.
        /// </summary>
        /// <remarks>
        /// Чтение ограничено владельцем и датой. При совпадении времени вытягивания
        /// порядок дополнительно определяется идентификатором по убыванию.
        /// Метод только читает данные.
        /// </remarks>
        /// <param name="query">Дата запроса в формате <c>yyyy-MM-dd</c>.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с датой и последним вытягиванием; поле <see cref="LastTarotDrawResponse.Draw"/>
        /// равно <c>null</c>, если за дату вытягиваний нет. Код 400 при отсутствии или
        /// некорректной дате, 401 при отсутствии действительного идентификатора текущего пользователя.
        /// </returns>
        /// <exception cref="OperationCanceledException">Запрос отменен.</exception>
        Task<InternalResponse<LastTarotDrawResponse>> GetLastTarotDrawAsync(
            SelectedDateQuery query,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Выбирает случайную карту из справочника и сохраняет новое вытягивание.
        /// </summary>
        /// <remarks>
        /// Карта выбирается заново при каждом вызове, в том числе может повториться.
        /// Чтение справочника и сохранение вытягивания выполняются в одной транзакции;
        /// выбранная строка справочника блокируется от удаления до фиксации. Пустой справочник дает 409.
        /// </remarks>
        /// <param name="request">Выбранная дата вытягивания.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 201 с сохраненным вытягиванием. Код 400 при отсутствии даты,
        /// 401 при отсутствии действительного идентификатора текущего пользователя,
        /// 409 при пустом справочнике карт.
        /// </returns>
        /// <exception cref="OperationCanceledException">Запрос отменен.</exception>
        Task<InternalResponse<TarotDrawResponse>> DrawTarotAsync(
            DrawTarotRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Возвращает последний бросок кубика пользователя независимо от даты.
        /// </summary>
        /// <remarks>
        /// Чтение ограничено владельцем. При совпадении времени броска порядок
        /// дополнительно определяется идентификатором по убыванию. Метод только читает данные.
        /// </remarks>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с последним броском; поле <see cref="LastDiceRollResponse.Roll"/> равно
        /// <c>null</c>, если бросков нет. Код 401 при отсутствии действительного
        /// идентификатора текущего пользователя.
        /// </returns>
        /// <exception cref="OperationCanceledException">Запрос отменен.</exception>
        Task<InternalResponse<LastDiceRollResponse>> GetLastDiceRollAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Генерирует равномерное значение от 1 до 6 и сохраняет бросок кубика.
        /// </summary>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 201 с сохраненным броском. Код 401 при отсутствии действительного
        /// идентификатора текущего пользователя.
        /// </returns>
        /// <exception cref="OperationCanceledException">Запрос отменен.</exception>
        Task<InternalResponse<DiceRollResponse>> RollDiceAsync(
            CancellationToken cancellationToken = default);
    }
}