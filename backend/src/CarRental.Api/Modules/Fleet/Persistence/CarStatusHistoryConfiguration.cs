using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.Modules.Identity.Domain;
using CarRental.Api.SharedKernel.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Fleet.Persistence;

internal sealed class CarStatusHistoryConfiguration : IEntityTypeConfiguration<CarStatusHistory>
{
    public void Configure(EntityTypeBuilder<CarStatusHistory> builder)
    {
        builder.ToTable("car_status_history", FleetSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_car_status_history_from_status", CheckConstraintSql.InEnum<CarStatus>("from_status"));
            table.HasCheckConstraint("ck_car_status_history_to_status", CheckConstraintSql.InEnum<CarStatus>("to_status"));
        });

        builder.Property(h => h.FromStatus).HasConversion<string>();
        builder.Property(h => h.ToStatus).HasConversion<string>();
        builder.Property(h => h.Reason).HasMaxLength(CarConfiguration.UnavailableReasonMaxLength);

        // Candidate key from the BCNF analysis.
        builder.HasIndex(h => new { h.CarId, h.ChangedAt }).IsUnique();

        builder.HasOne<Car>()
            .WithMany()
            .HasForeignKey(h => h.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        // Cross-module reference (Identity): foreign key only, no navigation.
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(h => h.ChangedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
