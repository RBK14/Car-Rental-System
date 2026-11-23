using CarRental.Api.Modules.Reservations.Payments;

namespace CarRental.Api.Modules.Reservations;

internal static class DependencyInjection
{
    /// <summary>
    /// Registers the public interfaces of the Reservations module.
    /// </summary>
    public static IServiceCollection AddReservations(this IServiceCollection services)
    {
        services.AddScoped<ICustomerReservations, CustomerReservations>();
        services.AddScoped<IRentalStatus, RentalStatuses>();
        services.AddScoped<ICarAvailability, CarAvailability>();
        services.AddSingleton<IPaymentGateway, SimulatedPaymentGateway>();

        return services;
    }
}
