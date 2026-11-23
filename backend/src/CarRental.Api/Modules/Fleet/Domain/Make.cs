namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Car make, a lookup table (table <c>makes</c>).
/// </summary>
internal sealed class Make
{
    public const int NameMaxLength = 100;

    public Make(string name)
    {
        Name = name;
    }

    private Make()
    {
    }

    public long Id { get; private set; }

    public string Name { get; private set; } = null!;

    /// <summary>Changes the display name. Uniqueness is enforced by the database (case-insensitive).</summary>
    public void Rename(string name) => Name = name;
}
