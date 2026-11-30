using CarRental.Api.Modules.Identity.Domain;

namespace CarRental.Api.Infrastructure.Persistence.Seeding;

/// <summary>
/// Demo accounts of the Development environment. The e-mail addresses are constants, so the reservation seeder
/// and the tests refer to the same accounts. Phone numbers are fictional (reserved 000 block).
/// </summary>
internal static class DemoAccounts
{
    public const string Staff1 = "pracownik1@auto.local";
    public const string Staff2 = "pracownik2@auto.local";

    /// <summary>Customer with many reservations in the past and in the future.</summary>
    public const string Regular = "jan.kowalski@auto.local";

    /// <summary>Customer without reservations.</summary>
    public const string New = "maria.nowak@auto.local";

    /// <summary>Customer with an outstanding debt.</summary>
    public const string Debtor = "tomasz.wisniewski@auto.local";

    public const string NoShow = "katarzyna.wojcik@auto.local";
    public const string Canceller = "marek.kaminski@auto.local";

    /// <summary>Customer without a phone number.</summary>
    public const string NoPhone = "ewa.lewandowska@auto.local";

    /// <summary>Customer locked by an administrator.</summary>
    public const string Locked = "pawel.dabrowski@auto.local";

    /// <summary>Customer with many active reservations.</summary>
    public const string Busy = "zofia.szymanska@auto.local";

    public static readonly IReadOnlyList<DemoAccount> All =
    [
        new(Staff1, "Anna", "Nowicka", "+48 000 000 001", Roles.Staff, Locked: false),
        new(Staff2, "Piotr", "Zieliński", "+48 000 000 002", Roles.Staff, Locked: false),
        new(Regular, "Jan", "Kowalski", "+48 000 000 101", Roles.Customer, Locked: false),
        new(New, "Maria", "Nowak", "+48 000 000 102", Roles.Customer, Locked: false),
        new(Debtor, "Tomasz", "Wiśniewski", "+48 000 000 103", Roles.Customer, Locked: false),
        new(NoShow, "Katarzyna", "Wójcik", "+48 000 000 104", Roles.Customer, Locked: false),
        new(Canceller, "Marek", "Kamiński", "+48 000 000 105", Roles.Customer, Locked: false),
        new(NoPhone, "Ewa", "Lewandowska", PhoneNumber: null, Roles.Customer, Locked: false),
        new(Locked, "Paweł", "Dąbrowski", "+48 000 000 106", Roles.Customer, Locked: true),
        new(Busy, "Zofia", "Szymańska", "+48 000 000 107", Roles.Customer, Locked: false),
    ];
}

/// <summary>A demo account; <paramref name="Locked"/> means locked indefinitely by an administrator.</summary>
internal sealed record DemoAccount(
    string Email,
    string FirstName,
    string LastName,
    string? PhoneNumber,
    string Role,
    bool Locked);
