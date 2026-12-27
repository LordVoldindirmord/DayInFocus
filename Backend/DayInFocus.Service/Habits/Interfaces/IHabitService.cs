using DayInFocus.DAL.Interfaces;
using DayInFocus.Domain.DTO.Request.Common;
using DayInFocus.Domain.DTO.Request.Habits;
using DayInFocus.Domain.DTO.Response.Habits;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Auth.Interfaces;

namespace DayInFocus.Service.Habits.Interfaces
{
    /// <summary>
    /// Управляет привычками текущего пользователя и отметками их выполнения по календарным дням.
    /// </summary>
    /// <remarks>
    /// <para>Владелец определяется по <see cref="ICurrentUserService.UserId"/>. При отсутствии
    /// действительного идентификатора методы возвращают код 401. Чтение и запись выполняются
    /// с ограничением по владельцу в запросах к БД.</para>
    /// <para>Привычка хранится отдельно от даты. Отсутствие записи отметки означает, что
    /// привычка за день не выполнена. Для чужой или отсутствующей привычки возвращается
    /// одинаковый код 404.</para>
    /// <para>Доступ к данным выполняет <see cref="IHabitRepository"/>. Бизнес-проверки
    /// и формирование ответов выполняются сервисом.</para>
    /// <para>При конфликте данных операция возвращает 409, при прочих сбоях 500.
    /// Отмена запроса передается вызывающему коду.</para>
    /// </remarks>
    public interface IHabitService
    {
        /// <summary>
        /// Возвращает привычки владельца и признак выполнения каждой за указанный день.
        /// </summary>
        /// <param name="request">Выбранная календарная дата; поле <see cref="SelectedDateQuery.Date"/> обязательно.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с привычками, отсортированными по времени создания и идентификатору,
        /// и признаком существования отметки за день. Коллекция пуста, если привычек нет.
        /// Код 400 при отсутствии даты, 401 при отсутствии действительного идентификатора владельца.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена через <paramref name="cancellationToken"/>.</exception>
        Task<InternalResponse<HabitsForDateResponse>> GetHabitsForDateAsync(
            SelectedDateQuery request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Создает привычку владельца и сохраняет ее название без лишних пробелов по краям.
        /// </summary>
        /// <param name="request">Название привычки; после <c>Trim()</c> должно содержать от 1 до 100 символов.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 201 с созданной привычкой и моментом создания в UTC.
        /// Код 400 при пустом названии или длине более 100 символов после обрезки,
        /// 401 при отсутствии действительного идентификатора владельца.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена через <paramref name="cancellationToken"/>.</exception>
        Task<InternalResponse<HabitResponse>> CreateHabitAsync(
            CreateHabitRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Устанавливает отметку выполнения привычки за указанный день идемпотентно.
        /// </summary>
        /// <remarks>
        /// Для <c>true</c> обеспечивает существование одной записи с ключом
        /// <c>(HabitId, Date)</c> атомарной вставкой с игнорированием совпадения ключа.
        /// Для <c>false</c> удаляет запись, если она есть. Повторные и конкурентные запросы
        /// с тем же значением завершаются успешно. Чтение владельца и изменение отметки
        /// выполняются в одной транзакции, строка привычки блокируется по идентификатору
        /// и владельцу через FOR UPDATE.
        /// </remarks>
        /// <param name="habitId">Идентификатор привычки из маршрута; должен быть непустым.</param>
        /// <param name="request">Дата отметки и признак выполнения; оба значения обязательны.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с итоговым состоянием отметки. Код 400 при пустом идентификаторе привычки,
        /// отсутствии даты или признака выполнения, 401 при отсутствии действительного
        /// идентификатора владельца, 404 для отсутствующей или чужой привычки с одинаковым ответом.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена через <paramref name="cancellationToken"/>.</exception>
        Task<InternalResponse<HabitCompletionResponse>> SetCompletionAsync(
            Guid habitId,
            SetHabitCompletionRequest request,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Возвращает текущие привычки владельца и выполненные отметки за диапазон дат.
        /// </summary>
        /// <remarks>
        /// Чтение привычек и отметок выполняется в транзакции RepeatableRead
        /// для согласованного снимка данных.
        /// </remarks>
        /// <param name="request">Границы диапазона включительно; обе даты обязательны.</param>
        /// <param name="cancellationToken">Токен отмены HTTP-запроса.</param>
        /// <returns>
        /// Код 200 с привычками, отсортированными по времени создания и идентификатору,
        /// и только сохраненными отметками с <c>IsCompleted = true</c>, отсортированными
        /// по дате и идентификатору привычки. Коллекции всегда массивы, в том числе пустые.
        /// Код 400 при отсутствии даты, начале позже окончания или диапазоне длиннее
        /// 366 календарных дней включительно, 401 при отсутствии действительного
        /// идентификатора владельца.
        /// </returns>
        /// <exception cref="OperationCanceledException">Операция отменена через <paramref name="cancellationToken"/>.</exception>
        Task<InternalResponse<HabitHistoryResponse>> GetHistoryAsync(
            HabitHistoryQuery request,
            CancellationToken cancellationToken = default);
    }
}