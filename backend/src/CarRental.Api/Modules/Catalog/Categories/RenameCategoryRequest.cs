namespace CarRental.Api.Modules.Catalog.Categories;

/// <summary>
/// Body of <c>PUT /api/admin/categories/{id}</c>: new display name.
/// </summary>
/// <param name="Name">Display name; trimmed before save; unique case-insensitively.</param>
internal sealed record RenameCategoryRequest(string Name);
