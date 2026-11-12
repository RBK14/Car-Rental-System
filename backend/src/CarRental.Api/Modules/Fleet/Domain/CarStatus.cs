namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Status stored in <c>cars</c>. Reserved, Rented and Late return are derived from reservations
/// and are not stored (RB-19).
/// </summary>
internal enum CarStatus
{
    Available,
    Unavailable,
    Retired,
}
