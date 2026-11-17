namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Body of <c>POST /api/admin/categories</c>: name and initial daily rate.
/// </summary>
/// <param name="Name">Display name; trimmed before save; unique case-insensitively.</param>
/// <param name="DailyRate">Daily rate in PLN for new reservations.</param>
internal sealed record CreateCategoryRequest(string Name, decimal? DailyRate);
