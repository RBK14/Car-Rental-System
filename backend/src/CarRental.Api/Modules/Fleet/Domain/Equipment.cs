namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Equipment item, a lookup table (table <c>equipment</c>); assigned to cars via <c>car_equipment</c>.
/// </summary>
internal sealed class Equipment
{
    public const int NameMaxLength = 100;

    public Equipment(string name)
    {
        Name = name;
    }

    private Equipment()
    {
    }

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Changes the display name. Uniqueness is enforced by the database (case-insensitive).</summary>
    public void Rename(string name) => Name = name;
}
