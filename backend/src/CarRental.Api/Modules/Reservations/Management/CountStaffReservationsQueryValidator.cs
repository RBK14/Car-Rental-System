using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Management;

/// <summary>
/// Validates <see cref="CountStaffReservationsQuery"/>: search length and the date range.
/// </summary>
internal sealed class CountStaffReservationsQueryValidator : AbstractValidator<CountStaffReservationsQuery>
{
    public CountStaffReservationsQueryValidator()
    {
        RuleFor(query => query.Search)
            .MaximumLength(LikePattern.SearchMaxLength)
            .WithError(Errors.Reservations.SearchTooLong);

        RuleFor(query => query)
            .Must(query => query.From is null || query.To is null || query.To > query.From)
            .WithError(Errors.Reservations.InvalidDateRange);
    }
}
