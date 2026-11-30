using CarRental.Api.Infrastructure.Persistence.Seeding;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Time;

using Microsoft.Extensions.Options;

namespace CarRental.UnitTests.Infrastructure.Persistence.Seeding;

public class DemoReservationsTests
{
    private static readonly TimeZoneInfo Warsaw = TimeZoneInfo.FindSystemTimeZoneById("Europe/Warsaw");

    private static readonly BusinessCalendar Calendar = new(Options.Create(new BusinessCalendarOptions()));

    /// <summary>
    /// Clock instants for the theories: midnight, noon and the last minutes of the business day, on a normal day, on
    /// both DST switch days of 2027 (23 and 25 hour days) and around the year end.
    /// </summary>
    public static TheoryData<int, int, int, int, int> ClockInstants => new()
    {
        { 2026, 12, 1, 0, 5 },
        { 2026, 11, 30, 12, 0 },
        { 2026, 11, 30, 23, 55 },
        { 2027, 3, 28, 0, 5 },
        { 2027, 3, 28, 12, 0 },
        { 2027, 3, 28, 23, 55 },
        { 2027, 10, 31, 0, 5 },
        { 2027, 10, 31, 12, 0 },
        { 2027, 10, 31, 23, 55 },
        { 2026, 12, 31, 23, 55 },
        { 2027, 1, 1, 0, 5 },
    };

    [Theory]
    [MemberData(nameof(ClockInstants))]
    public void Build_AtInstant_ValidatesAndKeepsEveryScenario(int year, int month, int day, int hour, int minute)
    {
        var now = Local(year, month, day, hour, minute);

        var plans = DemoReservations.Build(new DemoClock(now, Calendar));

        DemoReservations.Validate(plans, now);
        Assert.Equal(37, plans.Count);
        Assert.Equal(plans.Count, plans.Select(plan => plan.Key).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(ClockInstants))]
    public void Build_AtInstant_HasTheExpectedNumberPerStatus(int year, int month, int day, int hour, int minute)
    {
        var now = Local(year, month, day, hour, minute);

        var plans = DemoReservations.Build(new DemoClock(now, Calendar));

        var expected = new Dictionary<ReservationStatus, int>
        {
            [ReservationStatus.PendingPayment] = 4,
            [ReservationStatus.Confirmed] = 11,
            [ReservationStatus.CarIssued] = 5,
            [ReservationStatus.LateReturn] = 2,
            [ReservationStatus.Completed] = 9,
            [ReservationStatus.Cancelled] = 4,
            [ReservationStatus.NoShow] = 2,
        };
        var actual = plans
            .GroupBy(plan => plan.ExpectedStatus)
            .ToDictionary(group => group.Key, group => group.Count());
        Assert.Equivalent(expected, actual, strict: true);
    }

    [Theory]
    [MemberData(nameof(ClockInstants))]
    public void Build_AtInstant_LaterTodaySlotsAreAheadOfNowAndInsideToday(int year, int month, int day, int hour, int minute)
    {
        var now = Local(year, month, day, hour, minute);
        var clock = new DemoClock(now, Calendar);

        foreach (var slot in new[] { clock.LaterToday(11), clock.LaterToday(15), clock.LaterToday(17, 30), clock.LaterToday(16) })
        {
            Assert.True(slot > now, $"{slot:O} is not after {now:O}.");
            Assert.True(slot < clock.TodayEnd, $"{slot:O} is not before the end of today {clock.TodayEnd:O}.");
        }
    }

    [Theory]
    [MemberData(nameof(ClockInstants))]
    public void Clock_NextBusinessDayStartsWhereTodayEnds(int year, int month, int day, int hour, int minute)
    {
        // On a 23 or 25 hour day the next day must still start exactly at the end of today.
        var now = Local(year, month, day, hour, minute);
        var clock = new DemoClock(now, Calendar);

        Assert.Equal(clock.TodayEnd, clock.Day(1));
        Assert.Equal(clock.TodayStart, clock.Day(0));
    }

    [Fact]
    public void Clock_OnDaylightSavingStart_IsTwentyThreeHoursLong()
    {
        var clock = new DemoClock(Local(2027, 3, 28, 12, 0), Calendar);

        Assert.Equal(TimeSpan.FromHours(23), clock.TodayEnd - clock.TodayStart);
    }

    [Fact]
    public void Clock_OnDaylightSavingEnd_IsTwentyFiveHoursLong()
    {
        var clock = new DemoClock(Local(2027, 10, 31, 12, 0), Calendar);

        Assert.Equal(TimeSpan.FromHours(25), clock.TodayEnd - clock.TodayStart);
    }

    [Fact]
    public void Validate_StepInTheFuture_Throws()
    {
        var now = Local(2026, 11, 30, 12, 0);
        var plan = new DemoReservationBuilder("future", DemoAccounts.Regular, "DX 101AA", now + TimeSpan.FromDays(1), now + TimeSpan.FromDays(2))
            .Created(now - TimeSpan.FromDays(1))
            .PayAfter(TimeSpan.FromDays(2))
            .Build();

        Assert.Throws<InvalidOperationException>(() => DemoReservations.Validate([plan], now));
    }

    [Fact]
    public void Validate_StepOutOfOrder_Throws()
    {
        var now = Local(2026, 11, 30, 12, 0);
        var plan = new DemoReservationBuilder("order", DemoAccounts.Regular, "DX 101AA", now - TimeSpan.FromDays(2), now + TimeSpan.FromDays(1))
            .Created(now - TimeSpan.FromDays(3))
            .PayAfter(TimeSpan.Zero)
            .Build();

        Assert.Throws<InvalidOperationException>(() => DemoReservations.Validate([plan], now));
    }

    [Fact]
    public void Validate_OverlappingActiveRentalsOfOneCar_Throws()
    {
        var now = Local(2026, 11, 30, 12, 0);
        var first = new DemoReservationBuilder("first", DemoAccounts.Regular, "DX 101AA", now + TimeSpan.FromDays(1), now + TimeSpan.FromDays(4))
            .Created(now - TimeSpan.FromDays(1))
            .PayAfter(TimeSpan.FromMinutes(5))
            .Build();
        var second = new DemoReservationBuilder("second", DemoAccounts.Busy, "DX 101AA", now + TimeSpan.FromDays(3), now + TimeSpan.FromDays(5))
            .Created(now - TimeSpan.FromDays(1))
            .PayAfter(TimeSpan.FromMinutes(5))
            .Build();

        var error = Assert.Throws<InvalidOperationException>(() => DemoReservations.Validate([first, second], now));
        Assert.Contains("overlap", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void PlanMileage_PerCar_IncreasesAndReturnsAfterIssue()
    {
        var now = Local(2026, 11, 30, 12, 0);
        var plans = DemoReservations.Build(new DemoClock(now, Calendar));

        var mileages = DemoReservations.PlanMileage(plans, _ => 10_000);

        foreach (var car in plans.Where(plan => plan.IssuedAt is not null).GroupBy(plan => plan.FinalCar))
        {
            var last = 10_000;
            foreach (var plan in car.OrderBy(plan => plan.IssuedAt))
            {
                var mileage = mileages[plan.Key];
                Assert.True(mileage.Issue >= last, $"{plan.Key}: issue mileage goes back on {car.Key}.");
                if (mileage.Return is { } returned)
                {
                    Assert.True(returned >= mileage.Issue, $"{plan.Key}: return mileage is below the issue mileage.");
                    last = returned;
                }
                else
                {
                    last = mileage.Issue;
                }
            }
        }
    }

    private static DateTimeOffset Local(int year, int month, int day, int hour, int minute)
    {
        var local = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, Warsaw.GetUtcOffset(local));
    }
}
