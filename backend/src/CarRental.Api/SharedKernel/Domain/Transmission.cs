namespace CarRental.Api.SharedKernel.Domain;

/// <summary>
/// Transmission type. Shared by Fleet (car attribute) and Reservations (guarantee from RB-28).
/// </summary>
internal enum Transmission
{
    Manual,
    Automatic,
}
