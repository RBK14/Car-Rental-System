namespace CarRental.Api.Modules.Catalog;

internal static class DependencyInjection
{
    /// <summary>
    /// Registers the public interfaces of the Catalog module.
    /// </summary>
    public static IServiceCollection AddCatalog(this IServiceCollection services)
    {
        services.AddScoped<IPriceList, PriceList>();

        return services;
    }
}
