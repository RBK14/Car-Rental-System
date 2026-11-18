namespace CarRental.Api.SharedKernel.Time;

/// <summary>
/// Settings of <see cref="BusinessCalendar"/>, section <c>BusinessCalendar</c>.
/// </summary>
internal sealed class BusinessCalendarOptions
{
    public const string SectionName = "BusinessCalendar";

    /// <summary>
    /// IANA identifier of the business time zone.
    /// </summary>
    public string TimeZone { get; set; } = "Europe/Warsaw";

    /// <summary>
    /// Whether <see cref="TimeZone"/> names a time zone known to the system.
    /// </summary>
    public static bool IsValid(BusinessCalendarOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return TimeZoneInfo.TryFindSystemTimeZoneById(options.TimeZone ?? string.Empty, out _);
    }
}
