namespace CarRental.Api.Modules.Catalog.Domain;

/// <summary>
/// The rental period shared by the car search, the car details and the price preview.
/// </summary>
internal static class RentalPeriod
{
    /// <summary>
    /// RB-02: both dates are given and the return is later than the pickup.
    /// </summary>
    public static bool IsValid(DateTimeOffset? from, DateTimeOffset? to) =>
        from is not null && to is not null && to > from;
}
