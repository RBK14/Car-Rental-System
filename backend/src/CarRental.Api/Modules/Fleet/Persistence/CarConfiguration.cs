using CarRental.Api.Modules.Catalog.Domain;
using CarRental.Api.Modules.Fleet.Domain;
using CarRental.Api.SharedKernel.Domain;
using CarRental.Api.SharedKernel.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Fleet.Persistence;

internal sealed class CarConfiguration : IEntityTypeConfiguration<Car>
{
    public const int RegistrationNumberMaxLength = 16;

    /// <summary>
    /// Maximum length of the reason a car is unavailable, in <c>cars</c> and in <c>car_status_history</c>.
    /// </summary>
    public const int UnavailableReasonMaxLength = 500;

    public void Configure(EntityTypeBuilder<Car> builder)
    {
        builder.ToTable("cars", FleetSchema.Name, table =>
        {
            table.HasCheckConstraint("ck_cars_transmission", CheckConstraintSql.InEnum<Transmission>("transmission"));
            table.HasCheckConstraint("ck_cars_drivetrain", CheckConstraintSql.InEnum<Drivetrain>("drivetrain"));
            table.HasCheckConstraint("ck_cars_fuel_type", CheckConstraintSql.InEnum<FuelType>("fuel_type"));
            table.HasCheckConstraint("ck_cars_status", CheckConstraintSql.InEnum<CarStatus>("status"));
        });

        builder.Property(c => c.RegistrationNumber).HasMaxLength(RegistrationNumberMaxLength);
        builder.HasIndex(c => c.RegistrationNumber).IsUnique();

        // Superkey referenced by the composite foreign key from reservations, created in SQL in the migration.
        // A unique index instead of an EF alternate key, which would make CategoryId and Transmission read-only.
        builder.HasIndex(c => new { c.Id, c.CategoryId, c.Transmission }).IsUnique();

        builder.Property(c => c.Transmission).HasConversion<string>();
        builder.Property(c => c.Drivetrain).HasConversion<string>();
        builder.Property(c => c.FuelType).HasConversion<string>();
        builder.Property(c => c.Status).HasConversion<string>();
        builder.Property(c => c.UnavailableReason).HasMaxLength(UnavailableReasonMaxLength);
        builder.Property(c => c.PhotoPath).HasMaxLength(500);

        builder.Property(c => c.Version).IsRowVersion();

        builder.HasOne(c => c.Model)
            .WithMany()
            .HasForeignKey(c => c.ModelId)
            .OnDelete(DeleteBehavior.Restrict);

        // Cross-module reference (Catalog): foreign key only, no navigation.
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(c => c.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.Equipment)
            .WithMany()
            .UsingEntity(
                "car_equipment",
                equipment => equipment.HasOne(typeof(Equipment)).WithMany().HasForeignKey("EquipmentId")
                    .OnDelete(DeleteBehavior.Restrict),
                car => car.HasOne(typeof(Car)).WithMany().HasForeignKey("CarId"),
                join =>
                {
                    join.ToTable("car_equipment", FleetSchema.Name);
                    join.HasKey("CarId", "EquipmentId");
                });
    }
}
