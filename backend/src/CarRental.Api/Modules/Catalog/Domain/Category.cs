namespace CarRental.Api.Modules.Catalog.Domain;

/// <summary>
/// Car category with a daily rate in PLN (table <c>categories</c>).
/// </summary>
internal sealed class Category
{
    public const int NameMaxLength = 100;

    public const decimal MaxDailyRate = 10_000m;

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

    /// <summary>Changes the display name. Uniqueness is enforced by the database (case-insensitive).</summary>
    public void Rename(string name) => Name = name;

    /// <summary>
    /// Changes the daily rate used for new reservations. Existing reservations keep their stored rate (RB-07).
    /// </summary>
    public void ChangeDailyRate(decimal dailyRate) => DailyRate = dailyRate;
}
