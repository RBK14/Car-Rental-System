using ErrorOr;

namespace CarRental.Api.SharedKernel.Paging;

/// <summary>
/// Validation errors of the <c>page</c>, <c>pageSize</c> and <c>sort</c> query parameters, used by
/// <see cref="PageQueryValidator{TQuery}"/>.
/// </summary>
internal static class PagingErrors
{
    public static readonly Error InvalidPage = Error.Validation(
        "Paging.InvalidPage",
        "Page must be 1 or greater.");

    public static readonly Error InvalidPageSize = Error.Validation(
        "Paging.InvalidPageSize",
        $"Page size must be between 1 and {PageQuery.MaxPageSize}.");

    public static Error InvalidSort(IEnumerable<string> allowedFields) => Error.Validation(
        "Paging.InvalidSort",
        "Sort must list comma-separated fields, each at most once, optionally prefixed with '-' for descending "
            + $"order. Allowed fields: {string.Join(", ", allowedFields)}.");
}
