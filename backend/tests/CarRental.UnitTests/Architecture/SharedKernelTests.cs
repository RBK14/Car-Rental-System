using ArchUnitNET.Fluent;
using ArchUnitNET.xUnit;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace CarRental.UnitTests.Architecture;

/// <summary>
/// SharedKernel is the common foundation: it must not depend on modules or Infrastructure.
/// </summary>
public sealed class SharedKernelTests
{
    [Fact]
    public void SharedKernel_DoesNotDependOnModules()
    {
        Types().That()
            .ResideInNamespaceMatching(@"^CarRental\.Api\.SharedKernel(\.|$)")
            .Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching(@"^CarRental\.Api\.Modules(\.|$)"))
            .Because("SharedKernel must not depend on Modules.")
            .Check(ApiArchitecture.Instance);
    }

    [Fact]
    public void SharedKernel_DoesNotDependOnInfrastructure()
    {
        Types().That()
            .ResideInNamespaceMatching(@"^CarRental\.Api\.SharedKernel(\.|$)")
            .Should().NotDependOnAny(
                Types().That().ResideInNamespaceMatching(@"^CarRental\.Api\.Infrastructure(\.|$)"))
            .Because("SharedKernel must not depend on Infrastructure.")
            .Check(ApiArchitecture.Instance);
    }
}
