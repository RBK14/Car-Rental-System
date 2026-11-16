using CarRental.Api.SharedKernel.Validation;

using FluentValidation;

namespace CarRental.Api.SharedKernel.Paging;

/// <summary>
/// Shared rules for <c>page</c>, <c>pageSize</c> and <c>sort</c>. Each list derives its validator from it, passing its
/// sort fields and adding rules for its filters, so all errors of a request are returned together:
/// <code>
/// internal sealed record ReservationListQuery(...) : PageQuery(...);
///
/// internal sealed class ReservationListQueryValidator : PageQueryValidator&lt;ReservationListQuery&gt;
/// {
///     public ReservationListQueryValidator() : base(ReservationSorts.Map) { /* filter rules */ }
/// }
///
/// group.MapGet("/", ...).WithValidation&lt;ReservationListQuery&gt;();
/// </code>
/// </summary>
internal abstract class PageQueryValidator<TQuery> : AbstractValidator<TQuery>
    where TQuery : PageQuery
{
    protected PageQueryValidator(ISortFields sortFields)
    {
        ArgumentNullException.ThrowIfNull(sortFields);

        RuleFor(query => query.Page)
            .GreaterThanOrEqualTo(1)
            .WithError(PagingErrors.InvalidPage);

        RuleFor(query => query.PageSize)
            .InclusiveBetween(1, PageQuery.MaxPageSize)
            .WithError(PagingErrors.InvalidPageSize);

        RuleFor(query => query.Sort)
            .Must(sortFields.IsValid)
            .WithError(PagingErrors.InvalidSort(sortFields.Fields));
    }
}
