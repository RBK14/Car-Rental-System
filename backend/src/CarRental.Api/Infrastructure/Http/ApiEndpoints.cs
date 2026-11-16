using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Domain;

namespace CarRental.Api.Infrastructure.Http;

internal static class ApiEndpoints
{
    /// <summary>
    /// Sign-up, sign-in, sign-out and the current user; public apart from the endpoints that say otherwise.
    /// </summary>
    public const string AuthPrefix = "/api/auth";

    /// <summary>
    /// Staff panel endpoints, available to staff members and administrators (<see cref="AuthPolicy.Staff"/>).
    /// </summary>
    public const string StaffPrefix = "/api/staff";

    /// <summary>
    /// Administration endpoints, available to administrators only (<see cref="AuthPolicy.Admin"/>).
    /// </summary>
    public const string AdminPrefix = "/api/admin";

    /// <summary>
    /// Maps the endpoints of all modules under <c>/api</c>. The staff and admin groups require their policy for every
    /// endpoint in them, so a module cannot expose a back-office endpoint without authorization by mistake.
    /// </summary>
    public static WebApplication MapApi(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapGroup(AuthPrefix)
            .WithTags("Auth")
            .MapAuthEndpoints();

        // Empty for now: modules map their back-office endpoints here by chaining their own MapXxxEndpoints() calls.
        app.MapGroup(StaffPrefix)
            .RequireAuthorization(AuthPolicy.Staff);

        app.MapGroup(AdminPrefix)
            .RequireAuthorization(AuthPolicy.Admin);

        return app;
    }
}
