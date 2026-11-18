using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Api.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class MakeLookupNamesCaseInsensitive : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_models_make_id_name",
            schema: "fleet",
            table: "models");

        migrationBuilder.DropIndex(
            name: "ix_makes_name",
            schema: "fleet",
            table: "makes");

        migrationBuilder.DropIndex(
            name: "ix_equipment_name",
            schema: "fleet",
            table: "equipment");

        // Expression indexes: "BMW" and "bmw" collide. Same names as before so DatabaseErrorMap keeps working.
        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX ix_makes_name ON fleet.makes (lower(name));
            """);

        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX ix_models_make_id_name ON fleet.models (make_id, lower(name));
            """);

        migrationBuilder.Sql("""
            CREATE UNIQUE INDEX ix_equipment_name ON fleet.equipment (lower(name));
            """);

        // EF adds this for the make foreign key once the unique composite index is no longer in the model.
        migrationBuilder.CreateIndex(
            name: "ix_models_make_id",
            schema: "fleet",
            table: "models",
            column: "make_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_models_make_id",
            schema: "fleet",
            table: "models");

        migrationBuilder.Sql("""
            DROP INDEX fleet.ix_makes_name;
            """);

        migrationBuilder.Sql("""
            DROP INDEX fleet.ix_models_make_id_name;
            """);

        migrationBuilder.Sql("""
            DROP INDEX fleet.ix_equipment_name;
            """);

        migrationBuilder.CreateIndex(
            name: "ix_models_make_id_name",
            schema: "fleet",
            table: "models",
            columns: ["make_id", "name"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_makes_name",
            schema: "fleet",
            table: "makes",
            column: "name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_equipment_name",
            schema: "fleet",
            table: "equipment",
            column: "name",
            unique: true);
    }
}
