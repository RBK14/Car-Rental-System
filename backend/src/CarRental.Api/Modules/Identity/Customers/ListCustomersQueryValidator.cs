using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Identity.Customers;

/// <summary>
/// Validates <see cref="ListCustomersQuery"/>: paging and sorting, and the search length.
/// </summary>
internal sealed class ListCustomersQueryValidator : PageQueryValidator<ListCustomersQuery>
{
    public ListCustomersQueryValidator()
        : base(ListCustomers.Sorts)
    {
        RuleFor(query => query.Search)
            .MaximumLength(LikePattern.SearchMaxLength)
            .WithError(Errors.Identity.SearchTooLong);
    }
}
