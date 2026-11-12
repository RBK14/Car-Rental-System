using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.Modules.Reservations.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Reservations.Persistence;

internal sealed class HandoverProtocolConfiguration : IEntityTypeConfiguration<HandoverProtocol>
{
    public void Configure(EntityTypeBuilder<HandoverProtocol> builder)
    {
        builder.ToTable("handover_protocols", ReservationsSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_handover_protocols_kind", CheckConstraintSql.InEnum<HandoverKind>("kind"));
            table.HasCheckConstraint("ck_handover_protocols_energy_level", "energy_level BETWEEN 0 AND 100");
        });

        builder.Property(p => p.Kind).HasConversion<string>();
        builder.Property(p => p.Note).HasMaxLength(1000);

        // At most one issue and one return per reservation.
        builder.HasIndex(p => new { p.ReservationId, p.Kind }).IsUnique();

        // Cross-module reference (Identity): foreign key only, no navigation.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.PerformedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
