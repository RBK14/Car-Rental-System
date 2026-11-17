using CarRental.Api.Modules.Identity;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.IntegrationTests.Infrastructure;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarRental.IntegrationTests;

/// <summary>
/// Public <see cref="ICustomerDirectory"/> of the Identity module, as Reservations uses it for staff search.
/// </summary>
[Collection(ApiTestGroup.Name)]
public sealed class CustomerDirectoryTests(CarRentalApiFactory factory)
{
    [Fact]
    public async Task FindMatchingIds_MatchesLastNameAndIgnoresStaff()
    {
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(factory.Services, Roles.Customer, lastName: $"Kowalski{token}");
        await TestAccounts.CreateAsync(factory.Services, Roles.Staff, lastName: $"Kowalski{token}");

        await using var scope = factory.Services.CreateAsyncScope();
        var directory = scope.ServiceProvider.GetRequiredService<ICustomerDirectory>();

        var ids = await directory.FindMatchingIds($"Kowalski{token}").ToListAsync();

        Assert.Equal([customer.Id], ids);
    }

    [Fact]
    public async Task ListAsync_ReturnsContactDetailsForRequestedIds()
    {
        var token = TestAccounts.NewToken();
        var customer = await TestAccounts.CreateAsync(
            factory.Services,
            Roles.Customer,
            firstName: "Jan",
            lastName: $"Nowak{token}",
            phoneNumber: TestAccounts.NewPhoneDigits());

        await using var scope = factory.Services.CreateAsyncScope();
        var directory = scope.ServiceProvider.GetRequiredService<ICustomerDirectory>();

        var contacts = await directory.ListAsync([customer.Id, long.MaxValue], CancellationToken.None);

        var contact = Assert.Single(contacts);
        Assert.Equal(customer.Id, contact.Id);
        Assert.Equal("Jan", contact.FirstName);
        Assert.Equal($"Nowak{token}", contact.LastName);
        Assert.Equal(customer.Email, contact.Email);
        Assert.Equal(customer.PhoneNumber, contact.PhoneNumber);
    }
}
