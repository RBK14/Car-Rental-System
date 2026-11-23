using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Reservations.Persistence;

internal sealed class ReservationHistoryConfiguration : IEntityTypeConfiguration<ReservationHistory>
{
    /// <summary>
    /// Columns that belong to a specific operation and must be NULL for every other event.
    /// </summary>
    private const string NoCarOrTermOrPenalty =
        "old_car_id IS NULL AND new_car_id IS NULL AND old_end_at IS NULL AND new_end_at IS NULL "
        + "AND penalty_amount IS NULL AND penalty_reason IS NULL";

    /// <summary>
    /// Requires the columns filled by each <c>event</c> and leaves the others NULL.
    /// </summary>
    public const string EventColumnsCheckSql = $"""
        (
          (event = 'Created' AND from_status IS NULL AND to_status = 'PendingPayment' AND {NoCarOrTermOrPenalty})
          OR (event = 'Paid' AND (
                (from_status = 'PendingPayment' AND to_status = 'Confirmed')
                OR (from_status IS NULL AND to_status IS NULL)
              ) AND {NoCarOrTermOrPenalty})
          OR (event = 'Cancelled' AND from_status IN ('PendingPayment', 'Confirmed') AND to_status = 'Cancelled'
              AND {NoCarOrTermOrPenalty})
          OR (event = 'Issued' AND from_status = 'Confirmed' AND to_status = 'CarIssued' AND {NoCarOrTermOrPenalty})
          OR (event = 'Returned' AND from_status IN ('CarIssued', 'LateReturn') AND to_status = 'Completed'
              AND {NoCarOrTermOrPenalty})
          OR (event = 'MarkedLate' AND from_status = 'CarIssued' AND to_status = 'LateReturn' AND {NoCarOrTermOrPenalty})
          OR (event = 'MarkedNoShow' AND from_status = 'Confirmed' AND to_status = 'NoShow' AND {NoCarOrTermOrPenalty})
          OR (event = 'CarReplaced' AND from_status IS NULL AND to_status IS NULL
              AND old_car_id IS NOT NULL AND new_car_id IS NOT NULL AND old_car_id <> new_car_id
              AND old_end_at IS NULL AND new_end_at IS NULL
              AND penalty_amount IS NULL AND penalty_reason IS NULL)
          OR (event = 'TermExtended' AND from_status = 'LateReturn' AND to_status = 'CarIssued'
              AND old_car_id IS NULL AND new_car_id IS NULL
              AND old_end_at IS NOT NULL AND new_end_at IS NOT NULL AND new_end_at > old_end_at
              AND ((penalty_amount IS NULL AND penalty_reason IS NULL)
                OR (penalty_amount IS NOT NULL AND penalty_amount > 0 AND penalty_reason IS NOT NULL)))
        )
        """;

    public void Configure(EntityTypeBuilder<ReservationHistory> builder)
    {
        builder.ToTable("reservation_history", ReservationsSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_reservation_history_event", CheckConstraintSql.InEnum<ReservationEvent>("event"));
            table.HasCheckConstraint("ck_reservation_history_from_status", CheckConstraintSql.InEnum<ReservationStatus>("from_status"));
            table.HasCheckConstraint("ck_reservation_history_to_status", CheckConstraintSql.InEnum<ReservationStatus>("to_status"));
            table.HasCheckConstraint("ck_reservation_history_event_columns", EventColumnsCheckSql);
        });

        builder.Property(h => h.Event).HasConversion<string>();
        builder.Property(h => h.FromStatus).HasConversion<string>();
        builder.Property(h => h.ToStatus).HasConversion<string>();
        builder.Property(h => h.PenaltyAmount).HasPrecision(10, 2);
        builder.Property(h => h.PenaltyReason).HasMaxLength(500);
        builder.Property(h => h.Note).HasMaxLength(1000);

        // One row per operation (2NF).
        builder.HasIndex(h => new { h.ReservationId, h.ChangedAt }).IsUnique();

        // Cross-module references: foreign keys only, no navigations.
        builder.HasOne<Car>()
            .WithMany()
            .HasForeignKey(h => h.OldCarId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Car>()
            .WithMany()
            .HasForeignKey(h => h.NewCarId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(h => h.ChangedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
