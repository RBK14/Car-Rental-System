using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Modules.Reservations.Persistence;

/// <summary>
/// Model-level objects of the Reservations module that do not belong to a single entity type.
/// </summary>
internal static class ReservationsModelConfiguration
{
    /// <summary>
    /// Source of the running part of reservation numbers (<c>R-2026-000123</c>).
    /// </summary>
    public const string NumberSequence = "reservation_number_seq";

    public static ModelBuilder ConfigureReservationsModel(this ModelBuilder builder)
    {
        // Lets a GiST index combine car_id (equality) with period (overlap) in the exclusion constraint.
        builder.HasPostgresExtension("btree_gist");

        builder.HasSequence<long>(NumberSequence, ReservationsSchema.Name);

        return builder;
    }
}
