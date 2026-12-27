using DayInFocus.Domain.InternalModel.Account;

namespace DayInFocus.DAL.Interfaces
{
    /// <summary>
    /// Хранилище профиля пользователя и его интересов.
    /// </summary>
    /// <remarks>
    /// Возвращает только данные и проекции DTO, без HTTP-ответов. Изменяющие операции
    /// самостоятельно открывают явную транзакцию PostgreSQL, блокируют затронутые строки
    /// и фиксируют транзакцию только после выполнения всей операции.
    /// </remarks>
    public interface IAccountRepository
    {
        /// <summary>
        /// Читает дату рождения пользователя и весь каталог тем с отметкой его выбора.
        /// </summary>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="cancellationToken">Сигнал отмены чтения.</param>
        /// <returns>
        /// Данные профиля с каталогом тем либо <c>null</c>, если учетная запись отсутствует.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Необработанная ошибка чтения учетной записи или каталога.</exception>
        Task<AccountProfileData?> GetProfileAsync(
            Guid userId,
            CancellationToken cancellationToken);

        /// <summary>
        /// Обновляет дату рождения пользователя в явной транзакции с блокировкой его строки.
        /// </summary>
        /// <remarks>
        /// Строка пользователя читается с <c>SELECT ... FOR UPDATE</c> без отслеживания,
        /// а дата изменяется командой <c>ExecuteUpdate</c>. Транзакция фиксируется после
        /// чтения обновленного профиля и откатывается при ошибке или отмене.
        /// </remarks>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="birthDate">Проверенная сервисом дата рождения без времени.</param>
        /// <param name="cancellationToken">Сигнал отмены операции.</param>
        /// <returns>
        /// Данные обновленного профиля с каталогом тем либо <c>null</c>, если учетная запись отсутствует;
        /// в этом случае дата не изменяется.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Необработанная ошибка транзакции, блокировки или обновления.</exception>
        Task<AccountProfileData?> UpdateBirthDateAsync(
            Guid userId,
            DateOnly birthDate,
            CancellationToken cancellationToken);

        /// <summary>
        /// Заменяет выбор тем пользователя в одной транзакции.
        /// </summary>
        /// <remarks>
        /// Сначала блокирует таблицу тем в режиме <c>SHARE</c>, затем строку пользователя командой
        /// <c>SELECT ... FOR UPDATE</c> без отслеживания. Проверяет наличие всех переданных тем
        /// в каталоге, после чего атомарным upsert обновляет только признак <c>IsSelected</c>:
        /// существующие веса сохраняются, недостающие связи создаются с нулевым весом.
        /// При отсутствии учетной записи или неизвестной теме изменения не выполняются,
        /// а транзакция откатывается. При успехе возвращает обновленный профиль и фиксирует транзакцию.
        /// </remarks>
        /// <param name="userId">Идентификатор пользователя.</param>
        /// <param name="topicIds">Проверенный сервисом массив из 1-100 уникальных непустых GUID.</param>
        /// <param name="cancellationToken">Сигнал отмены операции.</param>
        /// <returns>
        /// Результат с признаками существования учетной записи и наличия всех тем в каталоге,
        /// а также обновленным профилем при успешном изменении.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Необработанная ошибка транзакции, блокировки или записи связей.</exception>
        Task<AccountInterestsUpdateResult> UpdateInterestsAsync(
            Guid userId,
            Guid[] topicIds,
            CancellationToken cancellationToken);
    }
}