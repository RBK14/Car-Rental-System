namespace CarRental.Api.SharedKernel.Persistence;

/// <summary>
/// Builds patterns for <c>EF.Functions.ILike</c> (PostgreSQL <c>ILIKE</c>) from user input. Always pass
/// <see cref="EscapeCharacter"/> as the third argument: the two-argument overload is translated by Npgsql to
/// <c>ILIKE ... ESCAPE ''</c>, which turns escaping off, so <c>%</c> and <c>_</c> would stop matching literally.
/// </summary>
internal static class LikePattern
{
    /// <summary>Maximum length of a search phrase accepted by the search endpoints.</summary>
    public const int SearchMaxLength = 100;

    /// <summary>Escape character used by <see cref="Contains"/>.</summary>
    public const string EscapeCharacter = "\\";

    /// <summary>
    /// Returns <c>%term%</c> for the trimmed <paramref name="term"/>, with <c>\</c>, <c>%</c> and <c>_</c> escaped
    /// by <see cref="EscapeCharacter"/>, so the user input is matched literally.
    /// </summary>
    public static string Contains(string term)
    {
        ArgumentNullException.ThrowIfNull(term);

        var escaped = term.Trim()
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

        return $"%{escaped}%";
    }
}
