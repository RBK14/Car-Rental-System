using CarRental.Api.Modules.Reservations.Booking;
using CarRental.Api.Modules.Reservations.Domain;

namespace CarRental.UnitTests.Modules.Reservations.Booking;

public class ReservationGroupsTests
{
    [Fact]
    public void StatusesOf_EveryStatusIsInExactlyOneGroup()
    {
        // A new status must be put in a tab, or the customer would not see such reservations.
        var grouped = Enum.GetValues<ReservationGroup>().SelectMany(ReservationGroups.StatusesOf).ToList();

        Assert.Equal(Enum.GetValues<ReservationStatus>().Order(), grouped.Order());
    }

    [Fact]
    public void StatusesOf_Active_IsTheSetThatBlocksTheCar()
    {
        Assert.Equal(ReservationStatuses.Active, ReservationGroups.StatusesOf(ReservationGroup.Active));
    }

    [Theory]
    [InlineData(nameof(ReservationStatus.PendingPayment), nameof(ReservationGroup.Active))]
    [InlineData(nameof(ReservationStatus.Confirmed), nameof(ReservationGroup.Active))]
    [InlineData(nameof(ReservationStatus.CarIssued), nameof(ReservationGroup.Active))]
    [InlineData(nameof(ReservationStatus.LateReturn), nameof(ReservationGroup.Active))]
    [InlineData(nameof(ReservationStatus.Completed), nameof(ReservationGroup.History))]
    [InlineData(nameof(ReservationStatus.NoShow), nameof(ReservationGroup.History))]
    [InlineData(nameof(ReservationStatus.Cancelled), nameof(ReservationGroup.Cancelled))]
    public void Of_ReturnsTheTabOfTheStatus(string status, string group)
    {
        Assert.Equal(Enum.Parse<ReservationGroup>(group), ReservationGroups.Of(Enum.Parse<ReservationStatus>(status)));
    }
}
