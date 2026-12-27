using Microsoft.Extensions.Logging;

namespace DayInFocus.Tests;

public sealed class RecordingLogger<T> : ILogger<T>
{
    public List<(LogLevel Level, Exception? Exception, string Message, IReadOnlyDictionary<string, object?> Properties)> Entries { get; } = [];

    /// <inheritdoc/>
    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull =>
            null;

    /// <inheritdoc/>
    public bool IsEnabled(LogLevel logLevel) =>
        true;

    /// <inheritdoc/>
    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        var properties = new Dictionary<string, object?>();

        if (state is IEnumerable<KeyValuePair<string, object?>> values)
        {
            foreach (var value in values)
            {
                properties[value.Key] = value.Value;
            }
        }

        Entries.Add((
            logLevel,
            exception,
            formatter(
                state,
                exception
            ),
            properties
        ));
    }
}