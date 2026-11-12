namespace CarRental.Api.Infrastructure.Persistence;

internal static class CheckConstraintSql
{
    /// <summary>
    /// SQL condition restricting a text column to the names of <typeparamref name="TEnum"/>,
    /// for enums stored as strings. NULL passes, as in any CHECK constraint.
    /// </summary>
    public static string InEnum<TEnum>(string column)
        where TEnum : struct, Enum
    {
        var values = string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"));

        return $"{column} IN ({values})";
    }
}
