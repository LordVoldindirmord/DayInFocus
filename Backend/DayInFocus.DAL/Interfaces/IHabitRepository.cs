using DayInFocus.Domain.DTO.Response.Habits;
using DayInFocus.Domain.Entity;
using DayInFocus.Domain.InternalModel.Habit;

namespace DayInFocus.DAL.Interfaces
{
    /// <summary>
    /// Внутреннее хранилище привычек и отметок их выполнения.
    /// </summary>
    /// <remarks>
    /// Каждый метод выполняет одну операцию целиком: запросы, изменения и транзакции
    /// не выходят за его пределы. Наружу возвращаются проекции DTO и внутренние модели
    /// без оболочек сервисного слоя.
    /// </remarks>
    public interface IHabitRepository
    {
        /// <summary>
        /// Получить привычки владельца и признак выполнения каждой за указанную дату.
        /// </summary>
        /// <param name="userId">Идентификатор владельца.</param>
        /// <param name="date">Календарная дата проверки отметок.</param>
        /// <param name="cancellationToken">Сигнал отмены чтения.</param>
        /// <returns>
        /// Привычки владельца, отсортированные по времени создания и идентификатору,
        /// с признаком существования отметки за дату. Пустой массив, если привычек нет.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Необработанная ошибка чтения привычек из БД.</exception>
        Task<HabitDayItemResponse[]> GetHabitsForDateAsync(
            Guid userId,
            DateOnly date,
            CancellationToken cancellationToken);

        /// <summary>
        /// Сохранить новую привычку владельца.
        /// </summary>
        /// <param name="habit">Новая привычка с непустыми Id и UserId, обрезанным названием и временем создания в UTC.</param>
        /// <param name="cancellationToken">Сигнал отмены сохранения.</param>
        /// <returns>Задача сохранения.</returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Microsoft.EntityFrameworkCore.DbUpdateException">Не удалось сохранить привычку.</exception>
        Task CreateHabitAsync(
            HabitEntity habit,
            CancellationToken cancellationToken);

        /// <summary>
        /// Установить отметку выполнения привычки владельца идемпотентно.
        /// </summary>
        /// <remarks>
        /// В транзакции блокирует строку привычки по идентификатору и владельцу через FOR UPDATE.
        /// При <c>isCompleted = true</c> атомарно вставляет запись, игнорируя совпадение составного
        /// ключа, при <c>false</c> удаляет существующую запись. Повторные и конкурентные вызовы
        /// с тем же значением завершаются успешно.
        /// </remarks>
        /// <param name="userId">Идентификатор владельца.</param>
        /// <param name="habitId">Идентификатор привычки.</param>
        /// <param name="date">Календарная дата отметки.</param>
        /// <param name="isCompleted">True для установки отметки, false для ее удаления.</param>
        /// <param name="cancellationToken">Сигнал отмены операции.</param>
        /// <returns>
        /// True, если привычка принадлежит владельцу и операция завершена;
        /// false, если привычка отсутствует или принадлежит другому пользователю.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">
        /// Необработанная ошибка чтения привычки или изменения отметки в БД.
        /// Транзакция откатывается при ошибке или отмене.
        /// </exception>
        Task<bool> SetCompletionAsync(
            Guid userId,
            Guid habitId,
            DateOnly date,
            bool isCompleted,
            CancellationToken cancellationToken);

        /// <summary>
        /// Получить текущие привычки владельца и выполненные отметки за диапазон дат.
        /// </summary>
        /// <remarks>
        /// Чтение выполняется в транзакции RepeatableRead, чтобы привычки и отметки
        /// относились к согласованному снимку данных.
        /// </remarks>
        /// <param name="userId">Идентификатор владельца.</param>
        /// <param name="from">Начальная дата диапазона включительно.</param>
        /// <param name="to">Конечная дата диапазона включительно.</param>
        /// <param name="cancellationToken">Сигнал отмены чтения.</param>
        /// <returns>
        /// Привычки владельца, отсортированные по времени создания и идентификатору,
        /// и только сохраненные выполненные отметки, отсортированные по дате
        /// и идентификатору привычки. Коллекции всегда массивы, в том числе пустые.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена.</exception>
        /// <exception cref="Exception">Необработанная ошибка чтения привычек или отметок из БД.</exception>
        Task<HabitHistoryData> GetHistoryAsync(
            Guid userId,
            DateOnly from,
            DateOnly to,
            CancellationToken cancellationToken);
    }
}