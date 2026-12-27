using DayInFocus.Domain.DTO.Request.Account;
using DayInFocus.Domain.DTO.Response.Account;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Account.Implementations;
using DayInFocus.Service.Auth.Interfaces;

namespace DayInFocus.Service.Account.Interfaces
{
    /// <summary>
    /// Управляет профилем текущего пользователя: датой рождения и выбором тем интересов.
    /// </summary>
    /// <remarks>
    /// Владелец определяется по <see cref="ICurrentUserService.UserId"/>.
    /// Изменения выполняются в явной транзакции PostgreSQL с блокировкой строки пользователя
    /// <c>SELECT ... FOR UPDATE</c>, чтобы параллельные запросы не перезаписывали результат
    /// друг друга. Возраст и знак зодиака рассчитываются через
    /// <see cref="BirthDateCalculator"/> по одной календарной дате UTC из
    /// <see cref="TimeProvider"/>.
    /// <para>При конфликте данных операция возвращает 409, при прочих сбоях 500.
    /// Отмена запроса передается вызывающему коду.</para>
    /// </remarks>
    public interface IAccountService
    {
        /// <summary>
        /// Возвращает профиль текущего пользователя и весь каталог тем с отметкой выбора.
        /// </summary>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с профилем: до заполнения даты рождения поля даты, возраста и знака зодиака
        /// равны <c>null</c>, а темы возвращаются массивом в порядке названия, затем идентификатора.
        /// Код 401, если действительный идентификатор текущего пользователя отсутствует
        /// или учетная запись не найдена.
        /// </returns>
        /// <exception cref="OperationCanceledException">Запрос отменен.</exception>
        Task<InternalResponse<ProfileResponse>> GetProfileAsync(
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Сохраняет дату рождения текущего пользователя и возвращает обновленный профиль.
        /// </summary>
        /// <remarks>
        /// Дата сверяется с текущей календарной датой UTC из <see cref="TimeProvider"/>.
        /// Минимальная допустимая дата равна текущей дате минус шесть лет и согласована
        /// с ограничением БД и расчетом полных лет, включая 29 февраля.
        /// Запись выполняет репозиторий в явной транзакции после блокировки строки пользователя.
        /// </remarks>
        /// <param name="request">Дата рождения без времени.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с обновленным профилем. Код 400, если дата отсутствует, находится в будущем
        /// или возраст меньше шести полных лет. Код 401, если действительный идентификатор
        /// текущего пользователя отсутствует или учетная запись не найдена.
        /// </returns>
        /// <exception cref="OperationCanceledException">Запрос отменен.</exception>
        Task<InternalResponse<ProfileResponse>> UpdateBirthDateAsync(
            UpdateBirthDateRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Полностью заменяет выбор тем интересов текущего пользователя и возвращает обновленный профиль.
        /// </summary>
        /// <remarks>
        /// Сначала проверяется весь набор: наличие, количество, отсутствие пустых и повторяющихся
        /// идентификаторов и принадлежность актуальному каталогу. В одной транзакции после
        /// блокировки таблицы тем и затем пользователя обновляется только признак
        /// <c>IsSelected</c> у существующих связей, поэтому их веса и оценки сохраняются.
        /// Для недостающих связей создаются строки с нулевым весом. Изменение сразу учитывается
        /// следующей новостной подборкой, читающей те же связи.
        /// </remarks>
        /// <param name="request">Полный набор выбранных тем.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с обновленным профилем. Код 400, если массив отсутствует, пуст, содержит
        /// больше 100 элементов, пустой или повторяющийся GUID либо неизвестную тему.
        /// Код 401, если действительный идентификатор текущего пользователя отсутствует
        /// или учетная запись не найдена.
        /// </returns>
        /// <exception cref="OperationCanceledException">Запрос отменен.</exception>
        Task<InternalResponse<ProfileResponse>> UpdateInterestsAsync(
            UpdateInterestsRequest request,
            CancellationToken cancellationToken = default);
    }
}