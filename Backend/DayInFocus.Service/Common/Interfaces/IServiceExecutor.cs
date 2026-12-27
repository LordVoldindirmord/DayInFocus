using DayInFocus.Domain.Enum;
using DayInFocus.Domain.ResponseModel;

namespace DayInFocus.Service.Common.Interfaces
{
    /// <summary>
    /// Выполняет операции сервисного слоя и преобразует исключения доступа к данным в ответы <see cref="InternalResponse{T}"/>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Успешный ответ и ответ с прикладной ошибкой возвращаются без изменений и без записи в журнал.
    /// Для каждого обработанного исключения создается одна структурированная запись журнала с исходным исключением и именем операции.
    /// </para>
    /// <para>
    /// <see cref="Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException"/> и <c>PostgresException</c> с кодами
    /// <see cref="Npgsql.PostgresErrorCodes.UniqueViolation"/>, <see cref="Npgsql.PostgresErrorCodes.ForeignKeyViolation"/>,
    /// <see cref="Npgsql.PostgresErrorCodes.SerializationFailure"/> или <see cref="Npgsql.PostgresErrorCodes.DeadlockDetected"/>
    /// в самом исключении или в любой его <see cref="Exception.InnerException"/> преобразуются в ответ
    /// <see cref="StatusCode.Conflict"/>. Остальные исключения преобразуются в ответ <see cref="StatusCode.InternalServerError"/>.
    /// </para>
    /// </remarks>
    public interface IServiceExecutor
    {
        /// <summary>
        /// Выполняет операцию и преобразует исключения доступа к данным в ответ <see cref="InternalResponse{T}"/>.
        /// </summary>
        /// <typeparam name="T">Тип данных в ответе операции.</typeparam>
        /// <param name="operation">Функция, возвращающая задачу с ответом операции. Не может быть <see langword="null"/>.</param>
        /// <param name="operationName">Имя операции для структурированного журнала. Не может быть <see langword="null"/>, пустой строкой или строкой из пробелов.</param>
        /// <param name="cancellationToken">Токен отмены. Проверяется до запуска операции; отмена во время выполнения операции пробрасывается вызывающему коду.</param>
        /// <returns>Исходный ответ, возвращенный операцией, либо ответ <see cref="StatusCode.Conflict"/> или <see cref="StatusCode.InternalServerError"/> при перехваченном исключении.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="operation"/> равен <see langword="null"/>.</exception>
        /// <exception cref="ArgumentException"><paramref name="operationName"/> равен <see langword="null"/>, пустой строке или содержит только пробелы.</exception>
        /// <exception cref="OperationCanceledException">Отмена запрошена до начала операции или операция отменена во время выполнения.</exception>
        Task<InternalResponse<T>> ExecuteAsync<T>(
            Func<Task<InternalResponse<T>>> operation,
            string operationName,
            CancellationToken cancellationToken = default);
    }
}