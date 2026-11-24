using CarRental.Api.Infrastructure.Security;
using CarRental.Api.Modules.Catalog.Cars;
using CarRental.Api.Modules.Catalog.Categories;
using CarRental.Api.Modules.Catalog.Offer;
using CarRental.Api.Modules.Fleet.Cars;
using CarRental.Api.Modules.Fleet.Dictionaries;
using CarRental.Api.Modules.Identity.Auth;
using CarRental.Api.Modules.Identity.Customers;
using CarRental.Api.Modules.Identity.Users;
using CarRental.Api.Modules.Reservations.Booking;
using CarRental.Api.Modules.Reservations.Dashboard;
using CarRental.Api.Modules.Reservations.Management;
using CarRental.Api.Modules.Reservations.Replacement;

namespace CarRental.Api.Infrastructure.Http;

internal static class ApiEndpoints
{
    /// <summary>
    /// Sign-up, sign-in, sign-out and the current user; public apart from the endpoints that say otherwise.
    /// </summary>
    public const string AuthPrefix = "/api/auth";

    /// <summary>
    /// The public car offer (search, car details, filter options, featured cars, price preview); no sign-in is needed.
    /// </summary>
    public const string CatalogPrefix = "/api/catalog";

    /// <summary>
    /// Customer reservation endpoints, available to customers only (<see cref="AuthPolicy.Customer"/>).
    /// </summary>
    public const string CustomerReservationsPrefix = "/api/reservations";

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

        app.MapGroup(CatalogPrefix)
            .MapGroup("/cars")
            .WithTags("Catalog")
            .MapCatalogCarEndpoints();

        app.MapGroup(CatalogPrefix)
            .WithTags("Catalog")
            .MapCatalogOfferEndpoints();

        app.MapGroup(CustomerReservationsPrefix)
            .RequireAuthorization(AuthPolicy.Customer)
            .WithTags("Reservations")
            .MapReservationEndpoints();

        // Modules map their back-office endpoints into sub-groups of this group, so they inherit its policy.
        var staff = app.MapGroup(StaffPrefix)
            .RequireAuthorization(AuthPolicy.Staff);

        staff.MapGroup("/customers")
            .WithTags("Customers")
            .MapCustomerEndpoints();

        staff.MapGroup("/cars")
            .WithTags("Cars")
            .MapCarEndpoints();

        staff.MapGroup("/cars")
            .WithTags("Reservations")
            .MapStaffCarReservationEndpoints();

        staff.MapGroup("/categories")
            .WithTags("Categories")
            .MapStaffCategoryEndpoints();

        staff.MapGroup("/reservations")
            .WithTags("Reservations")
            .MapStaffReservationEndpoints();

        staff.MapGroup("/conflicts")
            .WithTags("Reservations")
            .MapReservationConflictEndpoints();

        staff.MapGroup("/dashboard")
            .WithTags("Reservations")
            .MapStaffDashboardEndpoints();

        staff.MapGroup("/fleet")
            .WithTags("Fleet")
            .MapFleetDictionaryEndpoints();

        // Modules map their administration endpoints into sub-groups of this group, so they inherit its policy.
        var admin = app.MapGroup(AdminPrefix)
            .RequireAuthorization(AuthPolicy.Admin);

        admin.MapGroup("/users")
            .WithTags("Users")
            .MapUserEndpoints();

        admin.MapGroup("/categories")
            .WithTags("Categories")
            .MapCategoryEndpoints();

        admin.MapGroup("/fleet")
            .WithTags("Fleet")
            .MapFleetDictionaryAdminEndpoints();
        return app;
    }
}
