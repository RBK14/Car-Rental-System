using CarRental.Api.Modules.Reservations.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Reservations.Persistence;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("payments", ReservationsSchema.Name);

        builder.Property(p => p.Amount).HasPrecision(10, 2);

        // Candidate key from the BCNF analysis.
        builder.HasIndex(p => new { p.ReservationId, p.PaidAt }).IsUnique();
    }
}
