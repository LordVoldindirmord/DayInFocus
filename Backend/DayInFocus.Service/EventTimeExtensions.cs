namespace DayInFocus.Service;

internal static class EventTimeExtensions
{
    /// <summary>Приводит UTC к точности PostgreSQL, чтобы время события совпадало в POST и GET.</summary>
    /// <param name="clock">Часы приложения.</param>
    /// <returns>Текущий момент с точностью до микросекунды.</returns>
    internal static DateTimeOffset GetEventTime(this TimeProvider clock)
    {
        var now = clock.GetUtcNow();

        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}