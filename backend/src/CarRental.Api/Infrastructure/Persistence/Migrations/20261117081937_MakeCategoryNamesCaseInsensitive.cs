using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class MakeCategoryNamesCaseInsensitive : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_categories_name",
            schema: "catalog",
            table: "categories");

        // Expression index: "SUV" and "suv" collide. Same name as before so DatabaseErrorMap keeps working.
        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX ix_categories_name ON catalog.categories (lower(name));
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP INDEX catalog.ix_categories_name;
            """);

        migrationBuilder.CreateIndex(
            name: "ix_categories_name",
            schema: "catalog",
            table: "categories",
            column: "name",
            unique: true);
    }
}
