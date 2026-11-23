namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Body of <c>PUT /api/admin/categories/{id}/rate</c>: new daily rate for new reservations (RB-07).
/// </summary>
/// <param name="DailyRate">Daily rate in PLN.</param>
internal sealed record ChangeDailyRateRequest(decimal? DailyRate);
