using DayInFocus.Domain.Enum;
using DayInFocus.Domain.ResponseModel;
using DayInFocus.Service.Common.Implementations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using Xunit;

namespace DayInFocus.Tests;

public sealed class ServiceExecutorTests
{
    private const string OperationName = "AccountService.UpdateInterestsAsync";

    [Fact]
    public async Task ExecuteAsync_ReturnsOriginalSuccessResponseWithoutLogging()
    {
        var logger = new RecordingLogger<ServiceExecutor>();
        var executor = new ServiceExecutor(logger);
        var expected = CreatorResponse.Ok("value");

        var actual = await executor.ExecuteAsync(
            () => Task.FromResult(expected),
            OperationName
        );

        Assert.Same(
            expected,
            actual
        );
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task ExecuteAsync_ReturnsOriginalApplicationErrorResponseWithoutLogging()
    {
        var logger = new RecordingLogger<ServiceExecutor>();
        var executor = new ServiceExecutor(logger);
        var responses = new InternalResponse<string>[]
        {
            CreatorResponse.Created("created"),
            CreatorResponse.NoContent<string>(),
            CreatorResponse.BadRequest<string>("Некорректные данные"),
            CreatorResponse.Unauthorized<string>(),
            CreatorResponse.Forbidden<string>(),
            CreatorResponse.NotFound<string>(),
            CreatorResponse.Conflict<string>(),
            CreatorResponse.TooManyRequests<string>(),
            CreatorResponse.InternalError<string>(),
        };

        foreach (var expected in responses)
        {
            var actual = await executor.ExecuteAsync(
                () => Task.FromResult(expected),
                OperationName
            );

            Assert.Same(
                expected,
                actual
            );
        }

        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task ExecuteAsync_NullOperation_ThrowsArgumentNullExceptionWithoutLogging()
    {
        var logger = new RecordingLogger<ServiceExecutor>();
        var executor = new ServiceExecutor(logger);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => executor.ExecuteAsync<string>(
                null!,
                OperationName
            )
        );

        Assert.Empty(logger.Entries);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task ExecuteAsync_InvalidOperationName_ThrowsArgumentExceptionWithoutCallingOperation(
        string? operationName)
    {
        var logger = new RecordingLogger<ServiceExecutor>();
        var executor = new ServiceExecutor(logger);
        var operationCalled = false;
        Func<Task<InternalResponse<string>>> operation = () =>
        {
            operationCalled = true;
            return Task.FromResult(CreatorResponse.Ok("value"));
        };

        var exception = await Assert.ThrowsAnyAsync<ArgumentException>(
            () => executor.ExecuteAsync(
                operation,
                operationName!
            )
        );

        Assert.Equal(
            operationName is null,
            exception is ArgumentNullException
        );
        Assert.False(operationCalled);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task ExecuteAsync_CancellationBeforeStart_ThrowsAndSkipsOperationWithoutLogging()
    {
        using var cancellationSource = new CancellationTokenSource();
        cancellationSource.Cancel();
        var logger = new RecordingLogger<ServiceExecutor>();
        var executor = new ServiceExecutor(logger);
        var operationCalled = false;
        Func<Task<InternalResponse<string>>> operation = () =>
        {
            operationCalled = true;
            return Task.FromResult(CreatorResponse.Ok("value"));
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => executor.ExecuteAsync(
                operation,
                OperationName,
                cancellationSource.Token
            )
        );

        Assert.False(operationCalled);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task ExecuteAsync_CancellationDuringOperation_PropagatesExceptionWithoutLogging()
    {
        using var cancellationSource = new CancellationTokenSource();
        var expected = new OperationCanceledException(
            "Операция отменена",
            cancellationSource.Token
        );
        var logger = new RecordingLogger<ServiceExecutor>();
        var executor = new ServiceExecutor(logger);
        Func<Task<InternalResponse<string>>> operation = async () =>
        {
            cancellationSource.Cancel();
            await Task.Yield();

            return await Task.FromException<InternalResponse<string>>(expected);
        };

        var actual = await Assert.ThrowsAsync<OperationCanceledException>(
            () => executor.ExecuteAsync(
                operation,
                OperationName,
                cancellationSource.Token
            )
        );

        Assert.Same(
            expected,
            actual
        );
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task ExecuteAsync_DbUpdateConcurrencyException_ReturnsConflictAndLogsWarning()
    {
        var exception = new DbUpdateConcurrencyException("Concurrency conflict");
        await AssertFailureAsync(
            exception,
            StatusCode.Conflict,
            "Данные изменились. Обновите данные и повторите операцию",
            LogLevel.Warning
        );
    }

    [Theory]
    [InlineData(PostgresErrorCodes.UniqueViolation)]
    [InlineData(PostgresErrorCodes.ForeignKeyViolation)]
    [InlineData(PostgresErrorCodes.SerializationFailure)]
    [InlineData(PostgresErrorCodes.DeadlockDetected)]
    public async Task ExecuteAsync_DirectPostgresConflict_ReturnsConflictAndLogsWarning(
        string sqlState)
    {
        var exception = CreatePostgresException(sqlState);

        await AssertDataConflictLoggedAsync(exception);
    }

    [Theory]
    [InlineData(PostgresErrorCodes.UniqueViolation)]
    [InlineData(PostgresErrorCodes.ForeignKeyViolation)]
    [InlineData(PostgresErrorCodes.SerializationFailure)]
    [InlineData(PostgresErrorCodes.DeadlockDetected)]
    public async Task ExecuteAsync_PostgresConflictInDbUpdateException_ReturnsConflictAndLogsWarning(
        string sqlState)
    {
        var exception = new DbUpdateException(
            "Database update failed",
            CreatePostgresException(sqlState)
        );

        await AssertDataConflictLoggedAsync(exception);
    }

    [Fact]
    public async Task ExecuteAsync_PostgresConflictInDeepInnerChain_ReturnsConflictAndLogsWarning()
    {
        var exception = new InvalidOperationException(
            "Уровень 1",
            new DbUpdateException(
                "Уровень 2",
                new InvalidOperationException(
                    "Уровень 3",
                    CreatePostgresException(PostgresErrorCodes.UniqueViolation)
                )
            )
        );

        await AssertDataConflictLoggedAsync(exception);
    }

    [Fact]
    public async Task ExecuteAsync_PostgresNonConflictException_ReturnsInternalErrorAndLogsError()
    {
        var exception = CreatePostgresException(PostgresErrorCodes.NotNullViolation);

        await AssertInternalErrorLoggedAsync(exception);
    }

    [Fact]
    public async Task ExecuteAsync_UnexpectedException_ReturnsInternalErrorAndLogsError()
    {
        var exception = new InvalidOperationException("Непредвиденный сбой");

        await AssertInternalErrorLoggedAsync(exception);
    }

    /// <summary>Проверяет ответ 409 и единственное предупреждение.</summary>
    /// <param name="exception">Исключение операции.</param>
    /// <returns>Задача проверки ответа и журнала.</returns>
    private static Task AssertDataConflictLoggedAsync(Exception exception) =>
        AssertFailureAsync(
            exception,
            StatusCode.Conflict,
            "Конфликт данных. Обновите данные и повторите операцию",
            LogLevel.Warning
        );

    /// <summary>Проверяет ответ 500 и единственную запись об ошибке.</summary>
    /// <param name="exception">Исключение операции.</param>
    /// <returns>Задача проверки ответа и журнала.</returns>
    private static Task AssertInternalErrorLoggedAsync(Exception exception) =>
        AssertFailureAsync(
            exception,
            StatusCode.InternalServerError,
            "Не удалось выполнить операцию",
            LogLevel.Error
        );

    /// <summary>Проверяет безопасный ответ и структурированную запись с исходным исключением.</summary>
    /// <param name="exception">Исходная ошибка.</param>
    /// <param name="status">Ожидаемый код.</param>
    /// <param name="description">Публичное сообщение.</param>
    /// <param name="level">Уровень единственной записи.</param>
    /// <returns>Задача проверки исключения.</returns>
    private static async Task AssertFailureAsync(
        Exception exception,
        StatusCode status,
        string description,
        LogLevel level)
    {
        var logger = new RecordingLogger<ServiceExecutor>();
        var executor = new ServiceExecutor(logger);

        var actual = await executor.ExecuteAsync<string>(
            () => Task.FromException<InternalResponse<string>>(exception),
            OperationName
        );

        Assert.Equal(
            status,
            actual.StatusCode
        );
        Assert.Equal(
            description,
            actual.Description
        );
        Assert.False(actual.IsSuccess);
        Assert.Null(actual.Data);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(
            level,
            entry.Level
        );
        Assert.Same(
            exception,
            entry.Exception
        );
        Assert.Equal(
            OperationName,
            entry.Properties["OperationName"]
        );
        Assert.Contains(
            OperationName,
            entry.Message
        );
    }

    /// <summary>Создает исключение драйвера без соединения с БД.</summary>
    /// <param name="sqlState">Код PostgreSQL.</param>
    /// <returns>Тестовое исключение.</returns>
    private static PostgresException CreatePostgresException(string sqlState)
    {
        return new PostgresException(
            "Postgres error",
            "ERROR",
            "ERROR",
            sqlState
        );
    }
}