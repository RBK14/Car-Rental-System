using CarRental.Api.Modules.Fleet.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Fleet.Persistence;

internal sealed class EquipmentConfiguration : IEntityTypeConfiguration<Equipment>
{
    public void Configure(EntityTypeBuilder<Equipment> builder)
    {
        builder.ToTable("equipment", FleetSchema.Name);

        builder.Property(e => e.Name).HasMaxLength(Equipment.NameMaxLength);
        // Unique case-insensitive index on lower(name) is created in SQL in the migration
        // (EF cannot express an expression index without a computed column).
    }
}
