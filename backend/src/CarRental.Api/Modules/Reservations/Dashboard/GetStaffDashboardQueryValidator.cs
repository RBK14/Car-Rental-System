using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Reservations.Dashboard;

/// <summary>
/// Validates <see cref="GetStaffDashboardQuery"/>: the list limit.
/// </summary>
internal sealed class GetStaffDashboardQueryValidator : AbstractValidator<GetStaffDashboardQuery>
{
    public GetStaffDashboardQueryValidator()
    {
        RuleFor(query => query.Limit)
            .InclusiveBetween(GetStaffDashboard.MinLimit, GetStaffDashboard.MaxLimit)
            .WithError(Errors.Reservations.InvalidLimit);
    }
}
