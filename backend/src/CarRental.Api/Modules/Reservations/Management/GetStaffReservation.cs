using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet;
using CarRental.Api.Modules.Identity;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Staff details of one reservation: customer, car, payments, protocols, history, balance and notes.
/// </summary>
internal static class GetStaffReservation
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}", HandleAsync)
            .WithName("GetStaffReservation")
            .Produces<StaffReservationDetails>()
            .ProducesErrors(Errors.Reservations.NotFound);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        ICarCatalog cars,
        ICustomerDirectory customers,
        CancellationToken cancellationToken)
    {
        var reservation = await StaffReservationQueries.FindDetailsAsync(
            dbContext, cars, customers, id, cancellationToken);

        return reservation.ToResult(response => TypedResults.Ok(response));
    }
}
