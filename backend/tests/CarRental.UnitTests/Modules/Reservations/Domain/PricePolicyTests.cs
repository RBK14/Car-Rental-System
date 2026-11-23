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
}
