namespace CarRental.Api.SharedKernel.Paging;

/// <summary>
/// Paging and sorting query parameters of list endpoints, bound with <c>[AsParameters]</c>.
/// Each list has its own derived record (with its filters, if any), validated by a <see cref="PageQueryValidator{TQuery}"/>.
/// </summary>
/// <param name="Page">Page number, starting from 1.</param>
/// <param name="PageSize">Items per page, 1 to <see cref="MaxPageSize"/>.</param>
/// <param name="Sort">
/// Comma-separated fields, a leading minus means descending, e.g. <c>-startAt,number</c>.
/// Allowed fields are listed by the endpoint's <see cref="SortMap{T}"/>.
/// </param>
internal record PageQuery(int Page = 1, int PageSize = PageQuery.DefaultPageSize, string? Sort = null)
{
    public const int DefaultPageSize = 20;

    public const int MaxPageSize = 100;
}
