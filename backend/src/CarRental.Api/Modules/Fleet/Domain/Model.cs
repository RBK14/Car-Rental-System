namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Car model of a given make (table <c>models</c>, unique <c>(make_id, name)</c>).
/// </summary>
internal sealed class Model
{
    public const int NameMaxLength = 100;

    public Model(long makeId, string name)
    {
        MakeId = makeId;
        Name = name;
    }

    private Model()
    {
    }

    public long Id { get; private set; }

    public long MakeId { get; private set; }

    public Make Make { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    /// <summary>
    /// Changes the display name. The make stays as set at creation. Uniqueness within the make is enforced by the
    /// database (case-insensitive).
    /// </summary>
    public void Rename(string name) => Name = name;
}
