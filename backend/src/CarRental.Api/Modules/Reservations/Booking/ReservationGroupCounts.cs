namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Number of the customer's reservations in each tab of the reservation list.
/// </summary>
/// <param name="Active">Pending payment, confirmed, car issued or late return.</param>
/// <param name="History">Completed or no-show.</param>
/// <param name="Cancelled">Cancelled.</param>
internal sealed record ReservationGroupCounts(int Active, int History, int Cancelled);
