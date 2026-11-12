using CarRental.Api.Modules.Fleet.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Fleet.Persistence;

internal sealed class ModelConfiguration : IEntityTypeConfiguration<Model>
{
    public void Configure(EntityTypeBuilder<Model> builder)
    {
        builder.ToTable("models", FleetSchema.Name);

        builder.Property(m => m.Name).HasMaxLength(100);
        builder.HasIndex(m => new { m.MakeId, m.Name }).IsUnique();

        builder.HasOne(m => m.Make)
            .WithMany()
            .HasForeignKey(m => m.MakeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
