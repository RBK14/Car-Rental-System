using CarRental.Api.SharedKernel.Time;

using Microsoft.Extensions.Options;

namespace CarRental.UnitTests.SharedKernel.Time;

public class BusinessCalendarTests
{
    private static BusinessCalendar Create(string timeZone = "Europe/Warsaw") =>
        new(Options.Create(new BusinessCalendarOptions { TimeZone = timeZone }));

    [Fact]
    public void GetDay_SummerTime_StartsAtLocalMidnightInUtc()
    {
        var now = new DateTimeOffset(2041, 6, 10, 12, 0, 0, TimeSpan.Zero);

        var (from, to) = Create().GetDay(now);

        Assert.Equal(new DateTimeOffset(2041, 6, 9, 22, 0, 0, TimeSpan.Zero), from);
        Assert.Equal(new DateTimeOffset(2041, 6, 10, 22, 0, 0, TimeSpan.Zero), to);
    }

    [Fact]
    public void GetDay_WinterTime_StartsAtLocalMidnightInUtc()
    {
        var now = new DateTimeOffset(2041, 1, 10, 12, 0, 0, TimeSpan.Zero);

        var (from, to) = Create().GetDay(now);

        Assert.Equal(new DateTimeOffset(2041, 1, 9, 23, 0, 0, TimeSpan.Zero), from);
        Assert.Equal(new DateTimeOffset(2041, 1, 10, 23, 0, 0, TimeSpan.Zero), to);
    }

    [Fact]
    public void GetDay_LateEveningUtc_BelongsToNextLocalDay()
    {
        var now = new DateTimeOffset(2041, 6, 10, 22, 30, 0, TimeSpan.Zero);

        var (from, to) = Create().GetDay(now);

        Assert.Equal(new DateTimeOffset(2041, 6, 10, 22, 0, 0, TimeSpan.Zero), from);
        Assert.Equal(new DateTimeOffset(2041, 6, 11, 22, 0, 0, TimeSpan.Zero), to);
    }

    [Fact]
    public void GetDay_DaylightSavingStart_DayIsTwentyThreeHours()
    {
        // Europe/Warsaw moves to summer time on 2041-03-31 at 02:00.
        var now = new DateTimeOffset(2041, 3, 31, 12, 0, 0, TimeSpan.Zero);

        var (from, to) = Create().GetDay(now);

        Assert.Equal(TimeSpan.FromHours(23), to - from);
        Assert.Equal(new DateTimeOffset(2041, 3, 30, 23, 0, 0, TimeSpan.Zero), from);
    }

    [Fact]
    public void GetDay_DaylightSavingEnd_DayIsTwentyFiveHours()
    {
        // Europe/Warsaw moves back to winter time on 2041-10-27 at 03:00.
        var now = new DateTimeOffset(2041, 10, 27, 12, 0, 0, TimeSpan.Zero);

        var (from, to) = Create().GetDay(now);

        Assert.Equal(TimeSpan.FromHours(25), to - from);
    }

    [Fact]
    public void Options_UnknownTimeZone_IsInvalid() =>
        Assert.False(BusinessCalendarOptions.IsValid(new BusinessCalendarOptions { TimeZone = "Mars/Olympus" }));

    [Fact]
    public void Options_Default_IsValidWarsaw()
    {
        var options = new BusinessCalendarOptions();

        Assert.Equal("Europe/Warsaw", options.TimeZone);
        Assert.True(BusinessCalendarOptions.IsValid(options));
    }
}
