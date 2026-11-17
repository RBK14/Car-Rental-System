namespace CarRental.Api.Modules.Identity;

internal static class DependencyInjection
{
    /// <summary>
    /// Registers the public interfaces of the Identity module.
    /// </summary>
    public static IServiceCollection AddIdentityModule(this IServiceCollection services)
    {
        services.AddScoped<ICustomerDirectory, CustomerDirectory>();

        return services;
    }
}
