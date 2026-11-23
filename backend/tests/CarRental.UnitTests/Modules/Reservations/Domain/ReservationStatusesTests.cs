using CarRental.Api.Modules.Reservations.Domain;

namespace CarRental.UnitTests.Modules.Reservations.Domain;

public class ReservationStatusesTests
{
    [Fact]
    public void Active_IsBeforeIssuePlusInRental() =>
        Assert.Equal(
            ReservationStatuses.BeforeIssue.Concat(ReservationStatuses.InRental).Order(),
            ReservationStatuses.Active.Order());

    [Theory]
    [InlineData(nameof(ReservationStatus.Completed))]
    [InlineData(nameof(ReservationStatus.Cancelled))]
    [InlineData(nameof(ReservationStatus.NoShow))]
    public void FinalStatuses_AreNotActive(string statusName) =>
        Assert.DoesNotContain(Enum.Parse<ReservationStatus>(statusName), ReservationStatuses.Active);

    [Fact]
    public void IsInRental_MatchesOnlyIssuedAndLate()
    {
        var predicate = ReservationStatuses.IsInRental.Compile();

        foreach (var status in Enum.GetValues<ReservationStatus>())
        {
            var reservation = (Reservation)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(
                typeof(Reservation));
            typeof(Reservation).GetProperty(nameof(Reservation.Status))!.SetValue(reservation, status);

            Assert.Equal(
                status is ReservationStatus.CarIssued or ReservationStatus.LateReturn,
                predicate(reservation));
        }
    }
}
