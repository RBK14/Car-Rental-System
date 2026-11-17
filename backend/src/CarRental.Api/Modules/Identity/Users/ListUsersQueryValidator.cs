using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel;
using CarRental.Api.SharedKernel.Paging;
using CarRental.Api.SharedKernel.Persistence;
using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.Modules.Identity.Users;

/// <summary>
/// Validates <see cref="ListUsersQuery"/>: paging and sorting, the search length and the role filter.
/// The role is matched exactly (<c>Staff</c>, not <c>staff</c>), as the role names appear in the responses.
/// </summary>
internal sealed class ListUsersQueryValidator : PageQueryValidator<ListUsersQuery>
{
    public ListUsersQueryValidator()
        : base(ListUsers.Sorts)
    {
        RuleFor(query => query.Search)
            .MaximumLength(LikePattern.SearchMaxLength)
            .WithError(Errors.Identity.SearchTooLong);

        RuleFor(query => query.Role)
            .Must(role => string.IsNullOrEmpty(role) || Roles.All.Contains(role, StringComparer.Ordinal))
            .WithError(Errors.Identity.InvalidRole);
    }
}
