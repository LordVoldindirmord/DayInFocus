using DayInFocus.Domain.Entity;

namespace DayInFocus.DAL.Interfaces
{
    /// <summary>
    /// Внутреннее хранилище сессий. Каждый вызов самостоятельно сохраняет изменения.
    /// <para>Используется с отдельным scoped DbContext, без несохраненных бизнес-изменений.</para>
    /// </summary>
    public interface IUserSessionRepository
    {
        /// <summary>
        /// Сохранить новую сессию и очистить истекшие записи при очередном входе.
        /// </summary>
        /// <param name="session">Новая сессия с непустыми Id и UserId, защищенным билетом и сроком UTC.</param>
        /// <param name="now">Текущее время UTC для очистки истекших записей.</param>
        /// <param name="cancellationToken">Сигнал отмены записи.</param>
        /// <returns>Задача сохранения.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateException">Не удалось сохранить сессию.</exception>
        Task CreateAsync(
            UserSessionEntity session,
            DateTimeOffset now,
            CancellationToken cancellationToken);

        /// <summary>
        /// Получить неистекшую сессию без отслеживания.
        /// </summary>
        /// <param name="id">Идентификатор сессии.</param>
        /// <param name="now">Текущее время UTC.</param>
        /// <param name="cancellationToken">Сигнал отмены чтения.</param>
        /// <returns>Сессия либо null, если она отсутствует или истекла.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        Task<UserSessionEntity?> FindActiveAsync(
            Guid id,
            DateTimeOffset now,
            CancellationToken cancellationToken);

        /// <summary>
        /// Обновить только существующую неистекшую сессию одним UPDATE.
        /// <para>Отсутствующая запись не создается: конкурентное продление не отменяет logout.</para>
        /// </summary>
        /// <param name="session">Id существующей сессии и новые данные билета.</param>
        /// <param name="now">Текущее время UTC.</param>
        /// <param name="cancellationToken">Сигнал отмены обновления.</param>
        /// <returns>Задача обновления; отсутствие активной записи считается завершенной операцией.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        Task RenewAsync(
            UserSessionEntity session,
            DateTimeOffset now,
            CancellationToken cancellationToken);

        /// <summary>
        /// Отозвать одну сессию удалением записи; отсутствие записи допустимо.
        /// </summary>
        /// <param name="id">Идентификатор отзываемой сессии.</param>
        /// <param name="cancellationToken">Сигнал отмены удаления.</param>
        /// <returns>Задача отзыва.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        Task RemoveAsync(
            Guid id,
            CancellationToken cancellationToken);
    }
}