using CarRental.Api.Modules.Catalog.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CarRental.Api.Modules.Catalog.Persistence;

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.ToTable("categories", CatalogSchema.Name);

        builder.Property(c => c.Name).HasMaxLength(Category.NameMaxLength);
        // Unique case-insensitive index on lower(name) is created in SQL in the migration
        // (EF cannot express an expression index without a computed column).

        builder.Property(c => c.DailyRate).HasPrecision(10, 2);
    }
}
