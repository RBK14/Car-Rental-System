namespace CarRental.Api.Modules.Catalog.Cars;

/// <summary>
/// The public car offer: searching cars free in a period and the details of a car, both with the price for the period.
/// Mapped into the public catalog route group; no sign-in is needed.
/// </summary>
internal static class CatalogCarEndpoints
{
    public static RouteGroupBuilder MapCatalogCarEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        SearchCars.Map(group);
        GetCatalogCar.Map(group);

        return group;
    }
}
