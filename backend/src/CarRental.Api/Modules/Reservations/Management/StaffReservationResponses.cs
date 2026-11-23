using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// A reservation on the staff list.
/// </summary>
internal sealed record StaffReservationListItem(
    long Id,
    string Number,
    ReservationStatus Status,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    decimal DailyRate,
    int Days,
    decimal TotalPrice,
    decimal PenaltyAmount,
    decimal Balance,
    DateTimeOffset CreatedAt,
    StaffReservationCustomer Customer,
    StaffReservationCarSummary Car);

/// <summary>
/// Full reservation details for staff: customer, car, payments, protocols, history, balance and notes.
/// </summary>
internal sealed record StaffReservationDetails(
    long Id,
    string Number,
    ReservationStatus Status,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    decimal DailyRate,
    int Days,
    decimal TotalPrice,
    decimal PenaltyAmount,
    string? PenaltyReason,
    decimal Balance,
    string? Notes,
    DateTimeOffset CreatedAt,
    StaffReservationCustomer Customer,
    StaffReservationCarDetails Car,
    IReadOnlyList<StaffPaymentItem> Payments,
    IReadOnlyList<StaffHandoverProtocolItem> HandoverProtocols,
    IReadOnlyList<StaffReservationHistoryItem> History);

/// <summary>
/// Customer shown on a staff reservation.
/// </summary>
internal sealed record StaffReservationCustomer(
    long Id,
    string FirstName,
    string LastName,
    string Email,
    string? PhoneNumber);

/// <summary>
/// Assigned car as staff see it on a reservation list or conflict row.
/// </summary>
internal sealed record StaffReservationCarSummary(
    long Id,
    string RegistrationNumber,
    string Make,
    string Model,
    long CategoryId,
    string Category,
    Transmission Transmission);

/// <summary>
/// Assigned car on staff reservation details, including the current odometer reading.
/// </summary>
internal sealed record StaffReservationCarDetails(
    long Id,
    string RegistrationNumber,
    string Make,
    string Model,
    long CategoryId,
    string Category,
    Transmission Transmission,
    int Mileage);

/// <summary>
/// A payment towards the reservation.
/// </summary>
internal sealed record StaffPaymentItem(long Id, decimal Amount, DateTimeOffset PaidAt);

/// <summary>
/// An issue or return protocol.
/// </summary>
internal sealed record StaffHandoverProtocolItem(
    long Id,
    HandoverKind Kind,
    DateTimeOffset OccurredAt,
    int Mileage,
    int EnergyLevel,
    string? Note,
    long PerformedBy);

/// <summary>
/// One reservation history entry.
/// </summary>
internal sealed record StaffReservationHistoryItem(
    long Id,
    ReservationEvent Event,
    ReservationStatus? FromStatus,
    ReservationStatus? ToStatus,
    long? OldCarId,
    long? NewCarId,
    DateTimeOffset? OldEndAt,
    DateTimeOffset? NewEndAt,
    decimal? PenaltyAmount,
    string? PenaltyReason,
    long ChangedBy,
    DateTimeOffset ChangedAt,
    string? Note);
