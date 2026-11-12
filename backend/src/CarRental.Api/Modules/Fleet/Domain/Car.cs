using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Fleet car (table <c>cars</c>). The category belongs to the Catalog module, so the car holds only its identifier.
/// </summary>
internal sealed class Car
{
    private readonly List<Equipment> _equipment = [];

    public Car(
        string registrationNumber,
        long modelId,
        long categoryId,
        Transmission transmission,
        Drivetrain drivetrain,
        FuelType fuelType,
        int seats,
        int mileage)
    {
        RegistrationNumber = registrationNumber;
        ModelId = modelId;
        CategoryId = categoryId;
        Transmission = transmission;
        Drivetrain = drivetrain;
        FuelType = fuelType;
        Seats = seats;
        Mileage = mileage;
        Status = CarStatus.Available;
    }

    private Car()
    {
    }

    public long Id { get; private set; }

    public string RegistrationNumber { get; private set; } = null!;

    public long ModelId { get; private set; }

    public Model Model { get; private set; } = null!;

    public long CategoryId { get; private set; }

    public Transmission Transmission { get; private set; }

    public Drivetrain Drivetrain { get; private set; }

    public FuelType FuelType { get; private set; }

    public int Seats { get; private set; }

    public int Mileage { get; private set; }

    public CarStatus Status { get; private set; }

    public string? UnavailableReason { get; private set; }

    public string? PhotoPath { get; private set; }

    public IReadOnlyCollection<Equipment> Equipment => _equipment.AsReadOnly();

    public void ReplaceEquipment(IEnumerable<Equipment> equipment)
    {
        _equipment.Clear();
        _equipment.AddRange(equipment.Distinct());
    }

    /// <summary>
    /// Optimistic concurrency token (<c>xmin</c>).
    /// </summary>
    public uint Version { get; private set; }
}
