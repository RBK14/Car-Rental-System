using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Booking;

/// <summary>
/// Validates <see cref="ListMyReservationsQuery"/>: paging, sorting and the status filter
/// (a number outside the enum binds, so it is rejected here).
/// </summary>
internal sealed class ListMyReservationsQueryValidator : PageQueryValidator<ListMyReservationsQuery>
{
    public ListMyReservationsQueryValidator()
        : base(ListMyReservations.Sorts)
    {
        RuleFor(query => query.Status).IsInEnum().WithError(Errors.Reservations.InvalidStatus);
        RuleFor(query => query.Group).IsInEnum().WithError(Errors.Reservations.InvalidGroup);
    }
}
