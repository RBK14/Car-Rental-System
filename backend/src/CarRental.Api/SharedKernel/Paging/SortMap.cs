using System.Linq.Expressions;

namespace CarRental.Api.SharedKernel.Paging;

/// <summary>
/// Sort fields a list accepts, independent of the sorted type, so <see cref="PageQueryValidator{TQuery}"/> can check
/// the <c>sort</c> parameter.
/// </summary>
internal interface ISortFields
{
    IReadOnlyCollection<string> Fields { get; }

    /// <summary>
    /// <see langword="true"/> for an empty sort (default order) or comma-separated known fields, each at most once,
    /// optionally prefixed with a minus.
    /// </summary>
    bool IsValid(string? sort);
}

/// <summary>
/// Whitelist of fields a list can be sorted by, with the expressions they sort on. Only listed fields are accepted,
/// so clients cannot sort by unindexed or internal columns. Configure once (e.g. in a <c>static readonly</c> field)
/// and pass it to the list's <see cref="PageQueryValidator{TQuery}"/> and to <c>ToPagedAsync</c>.
/// </summary>
/// <typeparam name="T">Element type of the sorted query (entity or projected DTO).</typeparam>
internal sealed class SortMap<T> : ISortFields
{
    private delegate IOrderedQueryable<T> OrderBy(IQueryable<T> query, bool descending, bool thenBy);

    private readonly Dictionary<string, OrderBy> _fields = new(StringComparer.OrdinalIgnoreCase);
    private readonly OrderBy _tieBreaker;
    private string? _defaultSort;

    /// <param name="tieBreaker">
    /// Unique key (usually the id) appended to every sort, so rows with equal sort values keep a stable order
    /// and offset paging neither repeats nor skips them between pages.
    /// </param>
    public SortMap(Expression<Func<T, long>> tieBreaker)
    {
        ArgumentNullException.ThrowIfNull(tieBreaker);
        _tieBreaker = CreateOrderBy(tieBreaker);
    }

    public IReadOnlyCollection<string> Fields => _fields.Keys;

    /// <summary>Allows sorting by <paramref name="name"/> (as the client sends it, e.g. <c>startAt</c>).</summary>
    public SortMap<T> Add<TKey>(string name, Expression<Func<T, TKey>> key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(key);

        if (!_fields.TryAdd(name, CreateOrderBy(key)))
        {
            throw new ArgumentException($"Sort field '{name}' is already defined.", nameof(name));
        }

        return this;
    }

    /// <summary>Sort used when the client sends none, in the same format, e.g. <c>-startAt</c>.</summary>
    public SortMap<T> Default(string sort)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sort);
        if (Parse(sort) is null)
        {
            throw new ArgumentException($"Default sort '{sort}' uses fields that are not defined.", nameof(sort));
        }

        _defaultSort = sort;

        return this;
    }

    public bool IsValid(string? sort) => string.IsNullOrWhiteSpace(sort) || Parse(sort) is not null;

    /// <summary>
    /// Orders <paramref name="query"/> by <paramref name="sort"/> (or the default sort), then by the tie-breaker.
    /// </summary>
    /// <exception cref="ArgumentException">
    /// The sort is invalid: the request was not validated with <see cref="PageQueryValidator{TQuery}"/>.
    /// </exception>
    public IOrderedQueryable<T> Apply(IQueryable<T> query, string? sort)
    {
        ArgumentNullException.ThrowIfNull(query);

        var effectiveSort = string.IsNullOrWhiteSpace(sort) ? _defaultSort : sort;
        if (effectiveSort is null)
        {
            return _tieBreaker(query, descending: false, thenBy: false);
        }

        var fields = Parse(effectiveSort)
            ?? throw new ArgumentException($"Invalid sort '{effectiveSort}'; validate it with PageQueryValidator.", nameof(sort));

        IOrderedQueryable<T>? ordered = null;
        foreach (var (orderBy, descending) in fields)
        {
            ordered = orderBy(ordered ?? query, descending, thenBy: ordered is not null);
        }

        return _tieBreaker(ordered!, descending: false, thenBy: true);
    }

    private List<(OrderBy OrderBy, bool Descending)>? Parse(string sort)
    {
        var fields = new List<(OrderBy, bool)>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var segment in sort.Split(','))
        {
            var part = segment.Trim();
            var descending = part.StartsWith('-');
            var name = descending ? part[1..] : part;

            if (!_fields.TryGetValue(name, out var orderBy) || !seen.Add(name))
            {
                return null;
            }

            fields.Add((orderBy, descending));
        }

        return fields;
    }

    private static OrderBy CreateOrderBy<TKey>(Expression<Func<T, TKey>> key) =>
        (query, descending, thenBy) => (thenBy, descending) switch
        {
            (false, false) => query.OrderBy(key),
            (false, true) => query.OrderByDescending(key),
            (true, false) => ((IOrderedQueryable<T>)query).ThenBy(key),
            (true, true) => ((IOrderedQueryable<T>)query).ThenByDescending(key),
        };
}
