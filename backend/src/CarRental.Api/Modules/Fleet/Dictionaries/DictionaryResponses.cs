namespace CarRental.Api.Modules.Fleet.Dictionaries;

/// <summary>
/// A car make in the makes dictionary.
/// </summary>
/// <param name="Id">Make id.</param>
/// <param name="Name">Make name.</param>
/// <param name="ModelCount">Number of models of this make.</param>
internal sealed record MakeResponse(long Id, string Name, int ModelCount);

/// <summary>
/// A car model in the models dictionary.
/// </summary>
/// <param name="Id">Model id.</param>
/// <param name="MakeId">Id of the make the model belongs to.</param>
/// <param name="Name">Model name.</param>
/// <param name="CarCount">Number of cars of this model, of every status.</param>
internal sealed record ModelResponse(long Id, long MakeId, string Name, int CarCount);

/// <summary>
/// An equipment item in the equipment dictionary.
/// </summary>
/// <param name="Id">Equipment id.</param>
/// <param name="Name">Equipment name.</param>
/// <param name="CarCount">Number of cars that have this equipment, of every status.</param>
internal sealed record EquipmentResponse(long Id, string Name, int CarCount);
