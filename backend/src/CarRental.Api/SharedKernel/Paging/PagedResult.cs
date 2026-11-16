namespace CarRental.Api.SharedKernel.Paging;

/// <summary>
/// One page of a list returned by the API. <see cref="TotalCount"/> counts all items matching the filters.
/// </summary>
internal sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    /// <summary>Maps the items (e.g. entities to response DTOs) and keeps the paging information.</summary>
    public PagedResult<TResult> Map<TResult>(Func<T, TResult> selector)
    {
        ArgumentNullException.ThrowIfNull(selector);

        return new PagedResult<TResult>(Items.Select(selector).ToList(), Page, PageSize, TotalCount);
    }
}
