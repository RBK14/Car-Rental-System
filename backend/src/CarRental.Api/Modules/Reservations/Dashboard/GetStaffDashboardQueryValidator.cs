using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Dashboard;

/// <summary>
/// Validates <see cref="GetStaffDashboardQuery"/>: required day window, max 48 h, and list limit.
/// </summary>
internal sealed class GetStaffDashboardQueryValidator : AbstractValidator<GetStaffDashboardQuery>
{
    public GetStaffDashboardQueryValidator()
    {
        RuleFor(query => query.From)
            .NotNull()
            .WithError(Errors.Reservations.DateRangeRequired);

        RuleFor(query => query.To)
            .NotNull()
            .WithError(Errors.Reservations.DateRangeRequired);

        RuleFor(query => query)
            .Must(query => query.From is null || query.To is null || query.To > query.From)
            .WithError(Errors.Reservations.InvalidDateRange)
            .Must(query =>
                query.From is null
                || query.To is null
                || query.To - query.From <= GetStaffDashboard.MaxDateRange)
            .WithError(Errors.Reservations.DateRangeTooLong);

        RuleFor(query => query.Limit)
            .InclusiveBetween(GetStaffDashboard.MinLimit, GetStaffDashboard.MaxLimit)
            .WithError(Errors.Reservations.InvalidLimit);
    }
}
