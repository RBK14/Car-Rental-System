using ArchUnitNET.Fluent;
using ArchUnitNET.xUnit;

using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace CarRental.UnitTests.Architecture;

/// <summary>
/// Modules talk only through another module's root types (ports and DTOs) and its Domain enums.
/// Persistence may also reference Domain entities for foreign-key mappings.
/// </summary>
public sealed class ModuleBoundaryTests
{
    public static TheoryData<string, string> ModulePairs
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var source in ApiArchitecture.Modules)
            {
                foreach (var target in ApiArchitecture.Modules)
                {
                    if (source != target)
                    {
                        data.Add(source, target);
                    }
                }
            }

            return data;
        }
    }

    [Fact]
    public void KnownModules_MatchNamespacesInTheAssembly()
    {
        var found = ApiArchitecture.Instance.Types
            .Select(type => type.Namespace.FullName)
            .Where(ns => ns.StartsWith("CarRental.Api.Modules.", StringComparison.Ordinal))
            .Select(ns => ns["CarRental.Api.Modules.".Length..].Split('.')[0])
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(ApiArchitecture.Modules, found);
    }

    [Theory]
    [MemberData(nameof(ModulePairs))]
    public void Module_DoesNotDependOnAnotherModulesFeatureFolders(string source, string target)
    {
        // Feature folders are every nested namespace of the target except Domain (root types and Domain stay allowed).
        var forbidden = Types().That()
            .ResideInNamespaceMatching($@"^CarRental\.Api\.Modules\.{target}\.")
            .And().DoNotResideInNamespaceMatching($@"^CarRental\.Api\.Modules\.{target}\.Domain(\.|$)");

        Types().That()
            .ResideInNamespaceMatching($@"^CarRental\.Api\.Modules\.{source}(\.|$)")
            .Should().NotDependOnAny(forbidden)
            .Because(
                $"{source} may use only the root types and Domain of {target}, not its feature folders.")
            .Check(ApiArchitecture.Instance);
    }

    [Theory]
    [MemberData(nameof(ModulePairs))]
    public void NonPersistence_DoesNotDependOnAnotherModulesDomainEntities(string source, string target)
    {
        // Domain enums remain allowed; Classes() excludes enums.
        var forbidden = Classes().That()
            .ResideInNamespaceMatching($@"^CarRental\.Api\.Modules\.{target}\.Domain(\.|$)");

        Types().That()
            .ResideInNamespaceMatching($@"^CarRental\.Api\.Modules\.{source}(\.|$)")
            .And().DoNotResideInNamespaceMatching($@"^CarRental\.Api\.Modules\.{source}\.Persistence(\.|$)")
            .Should().NotDependOnAny(forbidden)
            .Because(
                $"{source} outside Persistence may use {target}.Domain enums only, not its entities.")
            .Check(ApiArchitecture.Instance);
    }
}
