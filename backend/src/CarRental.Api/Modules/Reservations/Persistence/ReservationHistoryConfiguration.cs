using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Reservations.Persistence;

internal sealed class ReservationHistoryConfiguration : IEntityTypeConfiguration<ReservationHistory>
{
    public void Configure(EntityTypeBuilder<ReservationHistory> builder)
    {
        builder.ToTable("reservation_history", ReservationsSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_reservation_history_event", CheckConstraintSql.InEnum<ReservationEvent>("event"));
            table.HasCheckConstraint("ck_reservation_history_from_status", CheckConstraintSql.InEnum<ReservationStatus>("from_status"));
            table.HasCheckConstraint("ck_reservation_history_to_status", CheckConstraintSql.InEnum<ReservationStatus>("to_status"));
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
