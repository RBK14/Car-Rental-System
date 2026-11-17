using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CarRental.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationHistoryEventCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_reservation_history_event_columns",
                schema: "reservations",
                table: "reservation_history",
                sql: "(\n  (event = 'Created' AND from_status IS NULL AND to_status = 'PendingPayment' AND old_car_id IS NULL AND new_car_id IS NULL AND old_end_at IS NULL AND new_end_at IS NULL AND penalty_amount IS NULL AND penalty_reason IS NULL)\n  OR (event = 'Paid' AND (\n        (from_status = 'PendingPayment' AND to_status = 'Confirmed')\n        OR (from_status IS NULL AND to_status IS NULL)\n      ) AND old_car_id IS NULL AND new_car_id IS NULL AND old_end_at IS NULL AND new_end_at IS NULL AND penalty_amount IS NULL AND penalty_reason IS NULL)\n  OR (event = 'Cancelled' AND from_status IN ('PendingPayment', 'Confirmed') AND to_status = 'Cancelled'\n      AND old_car_id IS NULL AND new_car_id IS NULL AND old_end_at IS NULL AND new_end_at IS NULL AND penalty_amount IS NULL AND penalty_reason IS NULL)\n  OR (event = 'Issued' AND from_status = 'Confirmed' AND to_status = 'CarIssued' AND old_car_id IS NULL AND new_car_id IS NULL AND old_end_at IS NULL AND new_end_at IS NULL AND penalty_amount IS NULL AND penalty_reason IS NULL)\n  OR (event = 'Returned' AND from_status IN ('CarIssued', 'LateReturn') AND to_status = 'Completed'\n      AND old_car_id IS NULL AND new_car_id IS NULL AND old_end_at IS NULL AND new_end_at IS NULL AND penalty_amount IS NULL AND penalty_reason IS NULL)\n  OR (event = 'MarkedLate' AND from_status = 'CarIssued' AND to_status = 'LateReturn' AND old_car_id IS NULL AND new_car_id IS NULL AND old_end_at IS NULL AND new_end_at IS NULL AND penalty_amount IS NULL AND penalty_reason IS NULL)\n  OR (event = 'MarkedNoShow' AND from_status = 'Confirmed' AND to_status = 'NoShow' AND old_car_id IS NULL AND new_car_id IS NULL AND old_end_at IS NULL AND new_end_at IS NULL AND penalty_amount IS NULL AND penalty_reason IS NULL)\n  OR (event = 'CarReplaced' AND from_status IS NULL AND to_status IS NULL\n      AND old_car_id IS NOT NULL AND new_car_id IS NOT NULL AND old_car_id <> new_car_id\n      AND old_end_at IS NULL AND new_end_at IS NULL\n      AND penalty_amount IS NULL AND penalty_reason IS NULL)\n  OR (event = 'TermExtended' AND from_status = 'LateReturn' AND to_status = 'CarIssued'\n      AND old_car_id IS NULL AND new_car_id IS NULL\n      AND old_end_at IS NOT NULL AND new_end_at IS NOT NULL AND new_end_at > old_end_at\n      AND ((penalty_amount IS NULL AND penalty_reason IS NULL)\n        OR (penalty_amount IS NOT NULL AND penalty_amount > 0 AND penalty_reason IS NOT NULL)))\n)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_reservation_history_event_columns",
                schema: "reservations",
                table: "reservation_history");
        }
    }
}
