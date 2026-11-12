namespace CarRental.Api.SharedKernel.Domain;

/// <summary>
/// Transmission type. Shared by Fleet (car attribute) and Reservations (guaranteed together with the category).
/// </summary>
internal enum Transmission
{
    Manual,
    Automatic,
}
