namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Car model of a given make (table <c>models</c>, unique <c>(make_id, name)</c>).
/// </summary>
internal sealed class Model
{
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
}
