using CarRental.Api.Modules.Fleet.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Fleet.Persistence;

internal sealed class MakeConfiguration : IEntityTypeConfiguration<Make>
{
    public void Configure(EntityTypeBuilder<Make> builder)
    {
        builder.ToTable("makes", FleetSchema.Name);

        builder.Property(m => m.Name).HasMaxLength(Make.NameMaxLength);
        // Unique case-insensitive index on lower(name) is created in SQL in the migration
        // (EF cannot express an expression index without a computed column).
    }
}
