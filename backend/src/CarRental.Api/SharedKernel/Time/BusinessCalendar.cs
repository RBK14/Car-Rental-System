using Microsoft.Extensions.Options;

namespace CarRental.Api.SharedKernel.Time;

/// <summary>
/// The rental's business time zone (one location, RB-12) and the notion of "today" derived from it. The same for every
/// caller, whatever time zone the client is in.
/// </summary>
internal sealed class BusinessCalendar
{
    private readonly TimeZoneInfo _timeZone;

    public BusinessCalendar(IOptions<BusinessCalendarOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZone);
    }

    /// <summary>
    /// The business day containing <paramref name="now"/> as the half-open range <c>[From, To)</c>, in UTC.
    /// </summary>
    public (DateTimeOffset From, DateTimeOffset To) GetDay(DateTimeOffset now)
    {
        var localDate = TimeZoneInfo.ConvertTime(now, _timeZone).Date;
        return (StartOfDay(localDate), StartOfDay(localDate.AddDays(1)));
    }

    private DateTimeOffset StartOfDay(DateTime localDate) =>
        new DateTimeOffset(localDate, _timeZone.GetUtcOffset(localDate)).ToUniversalTime();
}
