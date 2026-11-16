using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.SharedKernel.Paging;

internal static class PagingQueryableExtensions
{
    /// <summary>
    /// Sorts by <paramref name="sortMap"/> and returns the requested page with the total count (offset paging,
    /// two queries). <paramref name="pageQuery"/> must already be validated with <see cref="PageQueryValidator{TQuery}"/>
    /// (<c>.WithValidation&lt;T&gt;()</c> on the endpoint); invalid values are a programming error and throw.
    /// </summary>
    public static async Task<PagedResult<T>> ToPagedAsync<T>(
        this IQueryable<T> query,
        PageQuery pageQuery,
        SortMap<T> sortMap,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(pageQuery);
        ArgumentNullException.ThrowIfNull(sortMap);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageQuery.Page, 1, nameof(pageQuery));
        ArgumentOutOfRangeException.ThrowIfLessThan(pageQuery.PageSize, 1, nameof(pageQuery));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageQuery.PageSize, PageQuery.MaxPageSize, nameof(pageQuery));

        var sorted = sortMap.Apply(query, pageQuery.Sort);
        var totalCount = await query.CountAsync(cancellationToken);

        // A page past the end (or beyond what Skip can address) is empty, not an error.
        var skip = (long)(pageQuery.Page - 1) * pageQuery.PageSize;
        var items = skip < totalCount
            ? await sorted.Skip((int)skip).Take(pageQuery.PageSize).ToListAsync(cancellationToken)
            : [];

        return new PagedResult<T>(items, pageQuery.Page, pageQuery.PageSize, totalCount);
    }
}
