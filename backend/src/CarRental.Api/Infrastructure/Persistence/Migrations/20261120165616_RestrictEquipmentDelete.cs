using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RestrictEquipmentDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_car_equipment_equipment_equipment_id",
                schema: "fleet",
                table: "car_equipment");

            migrationBuilder.AddForeignKey(
                name: "fk_car_equipment_equipment_equipment_id",
                schema: "fleet",
                table: "car_equipment",
                column: "equipment_id",
                principalSchema: "fleet",
                principalTable: "equipment",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_car_equipment_equipment_equipment_id",
                schema: "fleet",
                table: "car_equipment");

            migrationBuilder.AddForeignKey(
                name: "fk_car_equipment_equipment_equipment_id",
                schema: "fleet",
                table: "car_equipment",
                column: "equipment_id",
                principalSchema: "fleet",
                principalTable: "equipment",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
