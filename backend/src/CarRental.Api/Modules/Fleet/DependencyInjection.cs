using CarRental.Api.Modules.Fleet.Photos;

namespace CarRental.Api.Modules.Fleet;

internal static class DependencyInjection
{
    /// <summary>
    /// Registers the services of the Fleet module: car photo storage and its settings.
    /// </summary>
    public static IServiceCollection AddFleet(this IServiceCollection services)
    {
        services.AddOptions<CarPhotoOptions>().BindConfiguration(CarPhotoOptions.SectionName);
        services.AddSingleton<CarPhotoStorage>();

        return services;
    }
}
