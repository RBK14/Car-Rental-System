using ArchUnitNET.Loader;

using ArchitectureModel = ArchUnitNET.Domain.Architecture;

namespace CarRental.UnitTests.Architecture;

/// <summary>
/// Shared ArchUnitNET model of <c>CarRental.Api</c>, loaded once for every architecture test.
/// </summary>
internal static class ApiArchitecture
{
    /// <summary>Module folders under <c>CarRental.Api.Modules</c>.</summary>
    public static readonly string[] Modules = ["Catalog", "Fleet", "Identity", "Reservations"];

    public static readonly ArchitectureModel Instance = new ArchLoader()
        .LoadAssemblies(typeof(Program).Assembly)
        .Build();
}
