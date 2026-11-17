namespace CarRental.Api.Modules.Reservations.Domain;

/// <summary>
/// Rental pricing: the number of started 24-hour periods between start and end (at least one), and the total price
/// as the daily rate times that number. Matches the PostgreSQL generated columns <c>days</c> and <c>total_price</c>.
/// </summary>
internal static class PricePolicy
{
    private static readonly TimeSpan Day = TimeSpan.FromHours(24);

    /// <summary>
    /// Number of started 24-hour periods between <paramref name="startAt"/> and <paramref name="endAt"/> (minimum 1).
    /// Requires <paramref name="endAt"/> &gt; <paramref name="startAt"/>.
    /// </summary>
    public static int Days(DateTimeOffset startAt, DateTimeOffset endAt)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(endAt, startAt);

        var hours = (endAt - startAt).TotalHours;

        return Math.Max(1, (int)Math.Ceiling(hours / Day.TotalHours));
    }

    /// <summary>
    /// Total price for the term at <paramref name="dailyRate"/> PLN per day.
    /// </summary>
    public static decimal TotalPrice(decimal dailyRate, DateTimeOffset startAt, DateTimeOffset endAt) =>
        dailyRate * Days(startAt, endAt);
}
