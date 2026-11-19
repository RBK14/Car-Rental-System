using ArchUnitNET.Fluent;
using ArchUnitNET.xUnit;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace CarRental.UnitTests.Architecture;

/// <summary>
/// The rich domain model of Reservations stays free of Infrastructure and ASP.NET Core.
/// </summary>
public sealed class ReservationsDomainTests
{
    [Fact]
    public void ReservationsDomain_DoesNotDependOnInfrastructure()
    {
        Types().That()
            .ResideInNamespaceMatching(@"^CarRental\.Api\.Modules\.Reservations\.Domain(\.|$)")
            .Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching(@"^CarRental\.Api\.Infrastructure(\.|$)"))
            .Because("Reservations.Domain must not depend on Infrastructure.")
            .Check(ApiArchitecture.Instance);
    }

    [Fact]
    public void ReservationsDomain_DoesNotDependOnAspNetCore()
    {
        Types().That()
            .ResideInNamespaceMatching(@"^CarRental\.Api\.Modules\.Reservations\.Domain(\.|$)")
            .Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching(@"^Microsoft\.AspNetCore(\.|$)"))
            .Because("Reservations.Domain must not depend on ASP.NET Core.")
            .Check(ApiArchitecture.Instance);
    }
}
