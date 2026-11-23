using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Validates <see cref="ListStaffReservationsQuery"/>: paging, sorting, search length, status and the date range.
/// </summary>
internal sealed class ListStaffReservationsQueryValidator : PageQueryValidator<ListStaffReservationsQuery>
{
    public ListStaffReservationsQueryValidator()
        : base(ListStaffReservations.Sorts)
    {
        RuleFor(query => query.Search)
            .MaximumLength(LikePattern.SearchMaxLength)
            .WithError(Errors.Reservations.SearchTooLong);

        RuleFor(query => query.Status).IsInEnum().WithError(Errors.Reservations.InvalidStatus);

        RuleFor(query => query)
            .Must(query => query.From is null || query.To is null || query.To > query.From)
            .WithError(Errors.Reservations.InvalidDateRange);
    }
}
