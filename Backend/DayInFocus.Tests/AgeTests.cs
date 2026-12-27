using DayInFocus.Service.Account.Implementations;
using Xunit;

namespace DayInFocus.Tests;

public sealed class AgeTests
{
    [Theory]
    [InlineData("2020-03-01", "2026-02-28", 5)]
    [InlineData("2020-03-01", "2026-03-01", 6)]
    [InlineData("2020-02-29", "2026-02-28", 5)]
    [InlineData("2020-02-29", "2026-03-01", 6)]
    [InlineData("2020-02-29", "2024-02-29", 4)]
    public void FullYearsFollowDatabaseCutoff(
        string birthday,
        string date,
        int expected)
    {
        var birth = DateOnly.ParseExact(
            birthday,
            "yyyy-MM-dd"
        );
        var today = DateOnly.ParseExact(
            date,
            "yyyy-MM-dd"
        );
        var age = BirthDateCalculator.GetAge(
            birth,
            today
        );

        Assert.Equal(
            expected,
            age
        );
        Assert.Equal(
            birth <= today.AddYears(-6),
            age >= 6
        );
    }
}