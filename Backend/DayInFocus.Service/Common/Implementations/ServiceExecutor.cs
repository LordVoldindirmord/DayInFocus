using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Common.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DayInFocus.Service.Common.Implementations
{
    public sealed class ServiceExecutor : IServiceExecutor
    {
        private readonly ILogger<ServiceExecutor> _logger;

        public ServiceExecutor(ILogger<ServiceExecutor> logger)
        {
            _logger = logger;
        }

        /// <inheritdoc/>
        public async Task<InternalResponse<T>> ExecuteAsync<T>(
            Func<Task<InternalResponse<T>>> operation,
            string operationName,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(operation);
            ArgumentException.ThrowIfNullOrWhiteSpace(operationName);
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                return await operation();
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (DbUpdateConcurrencyException exception)
            {
                _logger.LogWarning(
                    exception,
                    "Данные изменились при выполнении операции {OperationName}",
                    operationName
                );

                return CreatorResponse.Conflict<T>("Данные изменились. Обновите данные и повторите операцию");
            }
            catch (Exception exception) when (IsDataConflict(exception))
            {
                _logger.LogWarning(
                    exception,
                    "Конфликт данных при выполнении операции {OperationName}",
                    operationName
                );

                return CreatorResponse.Conflict<T>("Конфликт данных. Обновите данные и повторите операцию");
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Ошибка выполнения операции {OperationName}",
                    operationName
                );

                return CreatorResponse.InternalError<T>("Не удалось выполнить операцию");
            }
        }

        /// <summary>
        /// Проверяет наличие конфликта данных в исключении и цепочке его внутренних исключений.
        /// </summary>
        /// <param name="exception">Исходное исключение для проверки.</param>
        /// <returns><see langword="true"/>, если найдено <c>PostgresException</c> с конфликтным кодом ошибки; иначе <see langword="false"/>.</returns>
        private static bool IsDataConflict(Exception exception)
        {
            for (Exception? current = exception; current is not null; current = current.InnerException)
            {
                if (current is PostgresException postgresException &&
                    IsConflictSqlState(postgresException.SqlState))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Определяет, относится ли код ошибки PostgreSQL к конфликтам данных.
        /// </summary>
        /// <param name="sqlState">Код ошибки PostgreSQL.</param>
        /// <returns><see langword="true"/> для кодов нарушения уникальности, внешнего ключа, сериализации или взаимной блокировки; иначе <see langword="false"/>.</returns>
        private static bool IsConflictSqlState(string? sqlState)
        {
            return sqlState is
                PostgresErrorCodes.UniqueViolation or
                PostgresErrorCodes.ForeignKeyViolation or
                PostgresErrorCodes.SerializationFailure or
                PostgresErrorCodes.DeadlockDetected;
        }
    }
}