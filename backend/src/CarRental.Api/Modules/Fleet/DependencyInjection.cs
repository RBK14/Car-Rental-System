using CarRental.Api.Modules.Fleet.Photos;

namespace CarRental.Api.Modules.Fleet;

internal static class DependencyInjection
{
    /// <summary>
    /// Registers the services of the Fleet module: its public interfaces, and car photo storage with its settings.
    /// </summary>
    public static IServiceCollection AddFleet(this IServiceCollection services)
    {
        services.AddScoped<ICarCatalogQuery, CarCatalogQuery>();
        services.AddScoped<ICarAvailabilityCommand, CarAvailabilityCommand>();

        services.AddOptions<CarPhotoOptions>().BindConfiguration(CarPhotoOptions.SectionName);
        services.AddSingleton<CarPhotoStorage>();

        return services;
    }
}
