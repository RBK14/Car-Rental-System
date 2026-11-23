using CarRental.Api.Modules.Fleet.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Fleet.Persistence;

internal sealed class ModelConfiguration : IEntityTypeConfiguration<Model>
{
    public void Configure(EntityTypeBuilder<Model> builder)
    {
        builder.ToTable("models", FleetSchema.Name);

        builder.Property(m => m.Name).HasMaxLength(Model.NameMaxLength);
        // Unique case-insensitive index on (make_id, lower(name)) is created in SQL in the migration
        // (EF cannot express an expression index without a computed column).

        builder.HasOne(m => m.Make)
            .WithMany()
            .HasForeignKey(m => m.MakeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
