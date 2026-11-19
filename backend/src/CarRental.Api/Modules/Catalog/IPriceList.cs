namespace CarRental.Api.Modules.Catalog;

/// <summary>
/// Public read-only interface of the Catalog module: categories with their daily rates. Fleet uses it instead of
/// reading the categories table.
/// </summary>
internal interface IPriceList
{
    /// <summary>
    /// Categories of every status, not tracked. The query is not executed yet, so the caller joins, filters and sorts
    /// it in the database, e.g. with a join on <see cref="PriceListCategory.Id"/>.
    /// </summary>
    IQueryable<PriceListCategory> Categories { get; }
}

/// <summary>
/// A category as other modules see it. A class with settable properties rather than a positional record, so EF Core can
/// translate joins and filtering by its properties.
/// </summary>
internal sealed class PriceListCategory
{
    public long Id { get; init; }

    public string Name { get; init; } = string.Empty;

    /// <summary>Current daily rate of the category, in PLN.</summary>
    public decimal DailyRate { get; init; }
}
