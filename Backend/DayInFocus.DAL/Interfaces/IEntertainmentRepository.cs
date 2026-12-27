using DayInFocus.Domain.DTO.Response.Entertainment;
using DayInFocus.Domain.InternalModel.Entertainment;

namespace DayInFocus.DAL.Interfaces
{
    /// <summary>
    /// Хранилище развлекательных данных пользователя: ежедневных установок,
    /// вытягиваний карт Таро и бросков кубика.
    /// </summary>
    /// <remarks>
    /// Каждый метод выполняет одну законченную операцию с БД и не возвращает <see cref="IQueryable"/>.
    /// Чтение и запись ограничиваются идентификатором владельца. Изменяющие операции
    /// самостоятельно управляют транзакциями и сохранением изменений.
    /// </remarks>
    public interface IEntertainmentRepository
    {
        /// <summary>
        /// Возвращает установку на дату либо атомарно создает ее и читает дату рождения владельца.
        /// </summary>
        /// <remarks>
        /// Чтение даты рождения, вставка с <c>ON CONFLICT DO NOTHING</c> и чтение установки
        /// выполняются в одной транзакции. При параллельном создании одной и той же установки
        /// возвращается фактически сохраненная запись.
        /// </remarks>
        /// <param name="userId">Идентификатор владельца.</param>
        /// <param name="date">Календарная дата установки.</param>
        /// <param name="selectIndex">Выбор позиции из непустого набора в порядке ключей.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Установка, дата рождения и тексты гороскопов. При нехватке нужных вариантов возвращает null.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        Task<DailyInstallationData?> GetOrCreateDailyInstallationAsync(
            Guid userId,
            DateOnly date,
            Func<int, int> selectIndex,
            CancellationToken cancellationToken);

        /// <summary>
        /// Возвращает последнее вытягивание карты Таро владельца за выбранную дату.
        /// </summary>
        /// <remarks>
        /// При совпадении времени вытягивания порядок дополнительно определяется
        /// идентификатором по убыванию. Метод только читает данные.
        /// </remarks>
        /// <param name="userId">Идентификатор владельца.</param>
        /// <param name="date">Календарная дата вытягивания.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Последнее вытягивание либо <c>null</c>, если за дату записей нет.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        Task<TarotDrawResponse?> GetLastTarotDrawAsync(
            Guid userId,
            DateOnly date,
            CancellationToken cancellationToken);

        /// <summary>
        /// Выбирает случайную карту из справочника и сохраняет новое вытягивание.
        /// </summary>
        /// <remarks>
        /// Выбор карты и сохранение вытягивания выполняются в одной транзакции.
        /// Справочник блокируется на чтение до фиксации, чтобы выбранную карту нельзя было
        /// удалить до сохранения ссылки на нее. При пустом справочнике запись не создается.
        /// </remarks>
        /// <param name="id">Идентификатор нового вытягивания.</param>
        /// <param name="userId">Идентификатор владельца.</param>
        /// <param name="date">Календарная дата, выбранная пользователем.</param>
        /// <param name="drawnAt">Момент вытягивания в UTC.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Выбранная и сохраненная карта либо <c>null</c>, если справочник карт пуст.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Необработанная ошибка чтения или записи в БД.</exception>
        Task<TarotCardResponse?> CreateTarotDrawAsync(
            Guid id,
            Guid userId,
            DateOnly date,
            DateTimeOffset drawnAt,
            CancellationToken cancellationToken);

        /// <summary>
        /// Возвращает последний бросок кубика владельца независимо от даты.
        /// </summary>
        /// <remarks>
        /// При совпадении времени броска порядок дополнительно определяется
        /// идентификатором по убыванию. Метод только читает данные.
        /// </remarks>
        /// <param name="userId">Идентификатор владельца.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Последний бросок либо <c>null</c>, если бросков еще не было.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        Task<DiceRollResponse?> GetLastDiceRollAsync(
            Guid userId,
            CancellationToken cancellationToken);

        /// <summary>
        /// Сохраняет новый бросок кубика владельца.
        /// </summary>
        /// <param name="id">Идентификатор нового броска.</param>
        /// <param name="value">Выпавшее значение от 1 до 6 включительно.</param>
        /// <param name="rolledAt">Момент броска в UTC.</param>
        /// <param name="userId">Идентификатор владельца.</param>
        /// <param name="cancellationToken">Токен отмены операции.</param>
        /// <returns>Задача сохранения броска.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Необработанная ошибка записи в БД.</exception>
        Task AddDiceRollAsync(
            Guid id,
            int value,
            DateTimeOffset rolledAt,
            Guid userId,
            CancellationToken cancellationToken);
    }
}