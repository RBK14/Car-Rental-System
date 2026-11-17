using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Fleet car (table <c>cars</c>). The category belongs to the Catalog module, so the car holds only its identifier.
/// </summary>
internal sealed class Car
{
    public const int MinSeats = 1;

    public const int MaxSeats = 9;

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
    /// Replaces the editable data of the car. The status and the photo are changed separately
    /// (<see cref="ChangeStatus"/>, <see cref="SetPhoto"/>), the equipment with <see cref="ReplaceEquipment"/>.
    /// </summary>
    public void Update(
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
    }

    /// <summary>
    /// Changes the stored status and returns the history entry to save with the car. A reason is required for
    /// <see cref="CarStatus.Unavailable"/> and kept only for it; for the other statuses it is ignored and cleared.
    /// </summary>
    /// <param name="status">New status; may equal the current one, e.g. to replace the reason of an unavailable car.</param>
    /// <param name="reason">Why the car is unavailable.</param>
    /// <param name="changedBy">Identifier of the user making the change.</param>
    /// <param name="changedAt">Time of the change.</param>
    /// <exception cref="ArgumentException">The status is Unavailable and the reason is missing or blank.</exception>
    public CarStatusHistory ChangeStatus(CarStatus status, string? reason, long changedBy, DateTimeOffset changedAt)
    {
        if (status == CarStatus.Unavailable)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        }
        else
        {
            reason = null;
        }

        var entry = new CarStatusHistory(Id, Status, status, reason, changedBy, changedAt);

        Status = status;
        UnavailableReason = reason;

        return entry;
    }

    /// <summary>
    /// Sets the path of the car photo, relative to the media root.
    /// </summary>
    public void SetPhoto(string photoPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(photoPath);
        PhotoPath = photoPath;
    }

    /// <summary>
    /// Updates the mileage when <paramref name="mileage"/> is greater than the stored reading. An equal or lower
    /// reading leaves the mileage unchanged.
    /// </summary>
    /// <returns><see langword="true"/> when the mileage changed; otherwise <see langword="false"/>.</returns>
    public bool RecordMileage(int mileage)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(mileage);

        if (mileage <= Mileage)
        {
            return false;
        }

        Mileage = mileage;
        return true;
    }

    /// <summary>
    /// Optimistic concurrency token (<c>xmin</c>).
    /// </summary>
    public uint Version { get; private set; }
}
