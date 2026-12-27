using Xunit;

namespace DayInFocus.Tests;

internal sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DAYINFOCUS_TEST_DB")))
            Skip = "Для интеграционного сценария нужна отдельная пустая база DAYINFOCUS_TEST_DB";
    }
}