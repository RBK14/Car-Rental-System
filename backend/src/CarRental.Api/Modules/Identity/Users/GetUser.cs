using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Http;

namespace CarRental.Api.Modules.Identity.Users;

internal static class GetUser
{
    public const string Name = "GetUser";

    public static void Map(RouteGroupBuilder group) =>
        group.MapGet("/{id:long}", HandleAsync)
            .WithName(Name)
            .Produces<UserResponse>()
            .ProducesErrors(Errors.Identity.UserNotFound);

    private static async Task<IResult> HandleAsync(
        long id,
        AppDbContext dbContext,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var user = await UserQueries.FindAsync(dbContext, id, timeProvider.GetUtcNow(), cancellationToken);

        return user.ToResult(response => TypedResults.Ok(response));
    }
}
