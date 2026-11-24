namespace CarRental.Api.Modules.Catalog.Offer;

/// <summary>
/// Price of renting a car of a category for a period, computed like the price of a reservation (RB-06/07).
/// </summary>
/// <param name="Days">Number of started 24-hour periods charged (at least 1).</param>
/// <param name="DailyRate">Current daily rate of the category, in PLN.</param>
/// <param name="TotalPrice">Price of the whole rental: <paramref name="DailyRate"/> × <paramref name="Days"/>, in PLN.</param>
internal sealed record PricePreviewResponse(int Days, decimal DailyRate, decimal TotalPrice);
