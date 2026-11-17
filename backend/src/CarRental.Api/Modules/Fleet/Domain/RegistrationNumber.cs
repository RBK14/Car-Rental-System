namespace CarRental.Api.Modules.Fleet.Domain;

/// <summary>
/// Canonical form of registration numbers, so the unique index treats differently typed copies of a number as one.
/// </summary>
internal static class RegistrationNumber
{
    /// <summary>
    /// Upper case, without leading and trailing whitespace, with every run of whitespace replaced by one space,
    /// e.g. <c>" wa  101aa "</c> becomes <c>"WA 101AA"</c>.
    /// </summary>
    public static string Normalize(string registrationNumber)
    {
        ArgumentNullException.ThrowIfNull(registrationNumber);

        var parts = registrationNumber.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

        return string.Join(' ', parts).ToUpperInvariant();
    }
}
