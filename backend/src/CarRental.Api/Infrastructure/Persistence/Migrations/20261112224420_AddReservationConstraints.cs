using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateSequence(
                name: "reservation_number_seq",
                schema: "reservations");

            migrationBuilder.AddCheckConstraint(
                name: "ck_reservations_end_after_start",
                schema: "reservations",
                table: "reservations",
                sql: "end_at > start_at");

            migrationBuilder.CreateIndex(
                name: "ix_cars_id_category_id_transmission",
                schema: "fleet",
                table: "cars",
                columns: new[] { "id", "category_id", "transmission" },
                unique: true);

            // Term as a half-open range [start_at, end_at): back-to-back reservations do not overlap.
            // Built only for a valid term, so end_at < start_at fails on ck_reservations_end_after_start (23514)
            // rather than on the range constructor (22000).
            migrationBuilder.Sql("""
                ALTER TABLE reservations.reservations
                    ADD COLUMN period tstzrange
                    GENERATED ALWAYS AS (CASE WHEN end_at > start_at THEN tstzrange(start_at, end_at, '[)') END) STORED;
                """);

            // RB-01: a car cannot have two active reservations with overlapping terms (SQLSTATE 23P01).
            migrationBuilder.Sql("""
                ALTER TABLE reservations.reservations
                    ADD CONSTRAINT ex_reservations_car_period
                    EXCLUDE USING gist (car_id WITH =, period WITH &&)
                    WHERE (status IN ('PendingPayment', 'Confirmed', 'CarIssued', 'LateReturn'));
                """);

            // RB-28: the assigned car must match the guaranteed category and transmission (SQLSTATE 23503).
            migrationBuilder.Sql("""
                ALTER TABLE reservations.reservations
                    ADD CONSTRAINT fk_reservations_cars_car_category_transmission
                    FOREIGN KEY (car_id, category_id, transmission)
                    REFERENCES fleet.cars (id, category_id, transmission);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE reservations.reservations
                    DROP CONSTRAINT fk_reservations_cars_car_category_transmission,
                    DROP CONSTRAINT ex_reservations_car_period,
                    DROP COLUMN period;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "ck_reservations_end_after_start",
                schema: "reservations",
                table: "reservations");

            migrationBuilder.DropIndex(
                name: "ix_cars_id_category_id_transmission",
                schema: "fleet",
                table: "cars");

            migrationBuilder.DropSequence(
                name: "reservation_number_seq",
                schema: "reservations");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,");
        }
    }
}
