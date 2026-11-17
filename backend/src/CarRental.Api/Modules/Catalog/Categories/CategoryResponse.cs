namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// A car category as administrators see it: name and current daily rate for new reservations.
/// </summary>
/// <param name="Id">Category id.</param>
/// <param name="Name">Display name.</param>
/// <param name="DailyRate">Daily rate in PLN used for new reservations (RB-07).</param>
internal sealed record CategoryResponse(long Id, string Name, decimal DailyRate);
