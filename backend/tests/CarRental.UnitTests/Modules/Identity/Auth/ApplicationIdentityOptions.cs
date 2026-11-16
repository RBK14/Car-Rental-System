using CarRental.Api.Infrastructure.Security;

using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace CarRental.UnitTests.Modules.Identity.Auth;

/// <summary>
/// The Identity options exactly as the API configures them, so tests check the real password policy
/// instead of a copy of it.
/// </summary>
internal static class ApplicationIdentityOptions
{
    public static IOptions<IdentityOptions> Create()
    {
        using var services = new ServiceCollection()
            .AddIdentityAndAuthorization()
            .BuildServiceProvider();

        return Options.Create(services.GetRequiredService<IOptions<IdentityOptions>>().Value);
    }
}
