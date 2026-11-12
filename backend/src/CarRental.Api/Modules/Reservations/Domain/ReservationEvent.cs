namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Type of operation recorded in <c>reservation_history</c> (one row = one operation).
/// </summary>
internal enum ReservationEvent
{
    Created,
    Paid,
    Cancelled,
    Issued,
    Returned,
    MarkedLate,
    MarkedNoShow,
    CarReplaced,
    TermExtended,
}
