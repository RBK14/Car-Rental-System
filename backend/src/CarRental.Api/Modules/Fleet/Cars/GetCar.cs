using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Fleet.Cars;

internal static class GetCar
{
    public const string Name = "GetCar";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}", HandleAsync)
            .WithName(Name)
            .Produces<CarResponse>()
            .ProducesErrors(Errors.Fleet.CarNotFound);

    private static async Task<IResult> HandleAsync(long id, AppDbContext dbContext, CancellationToken cancellationToken)
    {
        var car = await CarQueries.FindAsync(dbContext, id, cancellationToken);

        return car.ToResult(response => TypedResults.Ok(response));
    }
}
