namespace CarRental.Api.Modules.Catalog.Domain;

/// <summary>
/// Car category with a daily rate in PLN (table <c>categories</c>).
/// </summary>
internal sealed class Category
{
    public Category(string name, decimal dailyRate)
    {
        Name = name;
        DailyRate = dailyRate;
    }

    private Category()
    {
    }

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    public decimal DailyRate { get; private set; }
}
