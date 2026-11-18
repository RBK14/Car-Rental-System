namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// A car category as administrators see it: name, current daily rate for new reservations and how many cars use it.
/// </summary>
/// <param name="Id">Category id.</param>
/// <param name="Name">Display name.</param>
/// <param name="DailyRate">Daily rate in PLN used for new reservations (RB-07).</param>
/// <param name="CarCount">Number of cars in this category, of every status.</param>
internal sealed record CategoryResponse(long Id, string Name, decimal DailyRate, int CarCount);
