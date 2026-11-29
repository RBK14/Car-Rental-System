using CarRental.Api.Modules.Reservations.Domain;

namespace CarRental.UnitTests.Modules.Reservations.Domain;

public class PricePolicyTests
{
    private static readonly DateTimeOffset StartAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(1, 1)]
    [InlineData(24, 1)]
    [InlineData(25, 2)]
    [InlineData(48, 2)]
    [InlineData(49, 3)]
    public void Days_CountsStarted24HourPeriods(int hours, int expectedDays)
    {
        Assert.Equal(expectedDays, PricePolicy.Days(StartAt, StartAt.AddHours(hours)));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(24 * 60, 1)]
    [InlineData((24 * 60) + 1, 2)]
    [InlineData((48 * 60) + 1, 3)]
    public void Days_AMinutePastAFullDay_StartsTheNextDay(int minutes, int expectedDays)
    {
        Assert.Equal(expectedDays, PricePolicy.Days(StartAt, StartAt.AddMinutes(minutes)));
    }

    [Theory]
    [InlineData(1, 150.00)]
    [InlineData(24, 150.00)]
    [InlineData(25, 300.00)]
    [InlineData(48, 300.00)]
    [InlineData(49, 450.00)]
    public void TotalPrice_IsDailyRateTimesDays(int hours, decimal expectedTotal)
    {
        Assert.Equal(expectedTotal, PricePolicy.TotalPrice(150m, StartAt, StartAt.AddHours(hours)));
    }

    [Fact]
    public void Days_WhenEndNotAfterStart_Throws()
    {
        Assert.ThrowsAny<ArgumentOutOfRangeException>(() => PricePolicy.Days(StartAt, StartAt));
    }

    [Fact]
    public void Days_WhenEndBeforeStart_Throws()
    {
        Assert.ThrowsAny<ArgumentOutOfRangeException>(() => PricePolicy.Days(StartAt, StartAt.AddMinutes(-1)));
    }

    [Theory]
    [InlineData(1, 1)]                       // the shortest possible rental is one day
    [InlineData(TimeSpan.TicksPerDay, 1)]    // exactly 24 hours
    [InlineData(TimeSpan.TicksPerDay + 1, 2)] // a single tick past 24 hours starts the next day
    public void Days_CountsStartedDaysToTheTick(long ticks, int expectedDays)
    {
        Assert.Equal(expectedDays, PricePolicy.Days(StartAt, StartAt.AddTicks(ticks)));
    }

    [Theory]
    [InlineData(7, 0, 7)]
    [InlineData(30, 0, 30)]
    [InlineData(30, 1, 31)]
    [InlineData(365, 0, 365)]
    public void Days_LongRental_CountsEveryStartedDay(int days, int extraMinutes, int expectedDays)
    {
        var endAt = StartAt.AddDays(days).AddMinutes(extraMinutes);

        Assert.Equal(expectedDays, PricePolicy.Days(StartAt, endAt));
    }

    [Fact]
    public void Days_AcrossTheChangeToSummerTime_CountsRealHours()
    {
        // 29.03.2026 Poland moves clocks from 2:00 to 3:00. 10:00 CET to 10:00 CEST next day is only 23 real hours,
        // and the price follows real time (RB-06), so it is one day.
        var startAt = new DateTimeOffset(2026, 3, 28, 10, 0, 0, TimeSpan.FromHours(1));
        var endAt = new DateTimeOffset(2026, 3, 29, 10, 0, 0, TimeSpan.FromHours(2));

        Assert.Equal(TimeSpan.FromHours(23), endAt - startAt);
        Assert.Equal(1, PricePolicy.Days(startAt, endAt));
    }

    [Fact]
    public void Days_AcrossTheChangeToWinterTime_CountsRealHours()
    {
        // 25.10.2026 clocks go back from 3:00 to 2:00: 10:00 CEST to 10:00 CET next day is 25 real hours, two days.
        var startAt = new DateTimeOffset(2026, 10, 24, 10, 0, 0, TimeSpan.FromHours(2));
        var endAt = new DateTimeOffset(2026, 10, 25, 10, 0, 0, TimeSpan.FromHours(1));

        Assert.Equal(TimeSpan.FromHours(25), endAt - startAt);
        Assert.Equal(2, PricePolicy.Days(startAt, endAt));
    }

    [Fact]
    public void Days_SameInstantsWithDifferentOffsets_GiveTheSameDays()
    {
        var utcEnd = StartAt.AddHours(30);

        Assert.Equal(
            PricePolicy.Days(StartAt, utcEnd),
            PricePolicy.Days(StartAt.ToOffset(TimeSpan.FromHours(1)), utcEnd.ToOffset(TimeSpan.FromHours(-5))));
    }

    [Theory]
    [InlineData("129.99", 49, "389.97")]
    [InlineData("0.01", 1, "0.01")]
    [InlineData("99999.99", 24, "99999.99")]
    public void TotalPrice_KeepsTheCentsOfTheRate(string dailyRate, int hours, string expectedTotal)
    {
        var rate = decimal.Parse(dailyRate, System.Globalization.CultureInfo.InvariantCulture);
        var expected = decimal.Parse(expectedTotal, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(expected, PricePolicy.TotalPrice(rate, StartAt, StartAt.AddHours(hours)));
    }
}
