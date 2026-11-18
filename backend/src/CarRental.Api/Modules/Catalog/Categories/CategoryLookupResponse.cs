namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// A car category in the staff lookup for the car form: id and display name only.
/// </summary>
/// <param name="Id">Category id.</param>
/// <param name="Name">Display name.</param>
internal sealed record CategoryLookupResponse(long Id, string Name);
