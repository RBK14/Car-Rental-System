namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// The public offer around the car search: the options of the search filters, featured cars for the home page, the
/// cars of the fleet and the price of a category for a period. Mapped into the public catalog route group; no sign-in
/// is needed.
/// </summary>
internal static class CatalogOfferEndpoints
{
    public static RouteGroupBuilder MapCatalogOfferEndpoints(this RouteGroupBuilder group)
    {
        ArgumentNullException.ThrowIfNull(group);

        GetCatalogFilters.Map(group);
        GetFeaturedCars.Map(group);
        ListFleetCars.Map(group);
        GetPricePreview.Map(group);

        return group;
    }
}
