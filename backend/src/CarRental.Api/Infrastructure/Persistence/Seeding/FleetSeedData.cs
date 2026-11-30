using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// Static data of the sample price list and fleet. <see cref="DatabaseSeeder"/> adds whatever is missing by name
/// (categories, makes, models, equipment) or registration number (cars) and never changes existing rows.
/// </summary>
internal static class FleetSeedData
{
    public const string Economy = "Ekonomiczna";
    public const string Compact = "Kompaktowa";
    public const string MidSize = "Średnia";
    public const string Suv = "SUV";
    public const string Premium = "Premium";
    public const string Van = "Van";

    public static readonly IReadOnlyList<CategorySeed> Categories =
    [
        new(Economy, 129.00m),
        new(Compact, 159.00m),
        new(MidSize, 199.00m),
        new(Suv, 249.00m),
        new(Premium, 349.00m),
        new(Van, 399.00m),
    ];

    /// <summary>Model names are unique across this list, so a car refers to its model by name only.</summary>
    public static readonly IReadOnlyList<ModelSeed> Models =
    [
        new("Toyota", "Yaris"),
        new("Toyota", "Corolla"),
        new("Toyota", "RAV4"),
        new("Skoda", "Fabia"),
        new("Skoda", "Octavia"),
        new("Volkswagen", "Golf"),
        new("Volkswagen", "Passat"),
        new("Volkswagen", "Touran"),
        new("Kia", "Ceed"),
        new("Kia", "Sportage"),
        new("BMW", "Seria 3"),
        new("BMW", "X3"),
        new("Tesla", "Model 3"),
        new("Fiat", "500"),
        new("Renault", "Clio"),
        new("Volkswagen", "ID.3"),
        new("Ford", "Focus"),
        new("Hyundai", "Tucson"),
        new("Mazda", "MX-5"),
        new("Volkswagen", "Multivan"),
        new("Mercedes-Benz", "Klasa V"),
    ];

    public static readonly IReadOnlyList<string> EquipmentNames =
    [
        "Klimatyzacja",
        "Tempomat",
        "Apple CarPlay / Android Auto",
        "Nawigacja GPS",
        "Czujniki parkowania",
        "Kamera cofania",
        "Podgrzewane fotele",
        "Hak holowniczy",
    ];

    /// <summary>
    /// Equipment of every car in a category; higher categories include everything below.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string[]> EquipmentByCategory = new Dictionary<string, string[]>
    {
        [Economy] = ["Klimatyzacja"],
        [Compact] = ["Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto"],
        [MidSize] = ["Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto", "Nawigacja GPS", "Czujniki parkowania"],
        [Suv] =
        [
            "Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto", "Nawigacja GPS", "Czujniki parkowania",
            "Kamera cofania", "Hak holowniczy",
        ],
        [Premium] =
        [
            "Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto", "Nawigacja GPS", "Czujniki parkowania",
            "Kamera cofania", "Podgrzewane fotele",
        ],
        [Van] =
        [
            "Klimatyzacja", "Tempomat", "Apple CarPlay / Android Auto", "Nawigacja GPS", "Czujniki parkowania",
            "Kamera cofania",
        ],
    };

    /// <summary>
    /// Every category with manual cars also has automatic ones, so a replacement car
    /// with the same transmission can be found.
    /// </summary>
    public static readonly IReadOnlyList<CarSeed> Cars =
    [
        new("DX 101AA", "Yaris", Economy, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 5, 42_000),
        new("DX 102AA", "Yaris", Economy, Transmission.Automatic, Drivetrain.Fwd, FuelType.Hybrid, 5, 18_000),
        new("DX 103AA", "Fabia", Economy, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 5, 61_000),
        new("DX 104AA", "Ceed", Compact, Transmission.Manual, Drivetrain.Fwd, FuelType.Diesel, 5, 73_000),
        new("DX 105AA", "Golf", Compact, Transmission.Automatic, Drivetrain.Fwd, FuelType.Petrol, 5, 35_000),
        new("DX 106AA", "Corolla", Compact, Transmission.Automatic, Drivetrain.Fwd, FuelType.Hybrid, 5, 22_000),
        new("DX 107AA", "Octavia", MidSize, Transmission.Manual, Drivetrain.Fwd, FuelType.Diesel, 5, 88_000),
        new("DX 108AA", "Octavia", MidSize, Transmission.Automatic, Drivetrain.Awd, FuelType.Diesel, 5, 54_000),
        new("DX 109AA", "Passat", MidSize, Transmission.Automatic, Drivetrain.Fwd, FuelType.Petrol, 5, 47_000),
        new("DX 110AA", "Touran", MidSize, Transmission.Manual, Drivetrain.Fwd, FuelType.Diesel, 7, 92_000),
        new("DX 111AA", "Sportage", Suv, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 5, 39_000),
        new("DX 112AA", "RAV4", Suv, Transmission.Automatic, Drivetrain.Awd, FuelType.Hybrid, 5, 27_000),
        new("DX 113AA", "Sportage", Suv, Transmission.Automatic, Drivetrain.Awd, FuelType.Diesel, 5, 51_000),
        new("DX 114AA", "Seria 3", Premium, Transmission.Automatic, Drivetrain.Rwd, FuelType.Petrol, 5, 31_000),
        new("DX 115AA", "X3", Premium, Transmission.Automatic, Drivetrain.Awd, FuelType.Diesel, 5, 44_000),
        new("DX 116AA", "Model 3", Premium, Transmission.Automatic, Drivetrain.Rwd, FuelType.Electric, 5, 15_000),
        new("DX 117AA", "500", Economy, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 4, 29_000),
        new("DX 118AA", "Clio", Economy, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 5, 37_000),
        new("DX 119AA", "ID.3", Compact, Transmission.Automatic, Drivetrain.Rwd, FuelType.Electric, 5, 21_000),
        new("DX 120AA", "Focus", Compact, Transmission.Manual, Drivetrain.Fwd, FuelType.Petrol, 5, 58_000),
        new("DX 121AA", "Tucson", Suv, Transmission.Automatic, Drivetrain.Awd, FuelType.Hybrid, 5, 33_000),
        new("DX 122AA", "MX-5", Premium, Transmission.Manual, Drivetrain.Rwd, FuelType.Petrol, 2, 24_000),
        new("DX 123AA", "Multivan", Van, Transmission.Manual, Drivetrain.Fwd, FuelType.Diesel, 7, 96_000),
        new("DX 124AA", "Klasa V", Van, Transmission.Automatic, Drivetrain.Rwd, FuelType.Diesel, 8, 64_000),
    ];

    internal sealed record CategorySeed(string Name, decimal DailyRate);

    internal sealed record ModelSeed(string Make, string Name);

    internal sealed record CarSeed(
        string RegistrationNumber,
        string Model,
        string Category,
        Transmission Transmission,
        Drivetrain Drivetrain,
        FuelType FuelType,
        int Seats,
        int Mileage);
}
