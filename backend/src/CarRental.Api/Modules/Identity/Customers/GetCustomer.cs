using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Identity.Customers;

internal static class GetCustomer
{
    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}", HandleAsync)
            .WithName("GetCustomer")
            .Produces<CustomerDetailsResponse>()
            .ProducesErrors(Errors.Identity.CustomerNotFound);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        ICustomerReservations customerReservations,
        CancellationToken cancellationToken)
    {
        var row = await CustomerQueries.ToRows(CustomerQueries.Customers(dbContext).Where(user => user.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

        ErrorOr<CustomerDetailsResponse> customer = row is null
            ? Errors.Identity.CustomerNotFound
            : new CustomerDetailsResponse(
                row.Id,
                row.FirstName,
                row.LastName,
                row.Email,
                row.PhoneNumber,
                await customerReservations.ListAsync(id, cancellationToken));

        return customer.ToResult(response => TypedResults.Ok(response));
    }
}
