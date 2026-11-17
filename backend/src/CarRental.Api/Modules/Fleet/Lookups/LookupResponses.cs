namespace CarRental.Api.Modules.Fleet.Lookups;

/// <summary>
/// A car make in the makes lookup.
/// </summary>
/// <param name="Id">Make id.</param>
/// <param name="Name">Make name.</param>
internal sealed record MakeResponse(long Id, string Name);

/// <summary>
/// A car model in the models lookup.
/// </summary>
/// <param name="Id">Model id.</param>
/// <param name="MakeId">Id of the make the model belongs to.</param>
/// <param name="Name">Model name.</param>
internal sealed record ModelResponse(long Id, long MakeId, string Name);

/// <summary>
/// An equipment item in the equipment lookup.
/// </summary>
/// <param name="Id">Equipment id.</param>
/// <param name="Name">Equipment name.</param>
internal sealed record EquipmentResponse(long Id, string Name);
