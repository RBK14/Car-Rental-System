using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CarRental.Api.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDomainTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_users_normalized_email",
                schema: "identity",
                table: "users");

            migrationBuilder.EnsureSchema(
                name: "fleet");

            migrationBuilder.EnsureSchema(
                name: "catalog");

            migrationBuilder.EnsureSchema(
                name: "reservations");

            migrationBuilder.CreateTable(
                name: "categories",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    daily_rate = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_categories", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "equipment",
                schema: "fleet",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_equipment", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "makes",
                schema: "fleet",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_makes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "models",
                schema: "fleet",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    make_id = table.Column<long>(type: "bigint", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_models", x => x.id);
                    table.ForeignKey(
                        name: "fk_models_makes_make_id",
                        column: x => x.make_id,
                        principalSchema: "fleet",
                        principalTable: "makes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "cars",
                schema: "fleet",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    registration_number = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    model_id = table.Column<long>(type: "bigint", nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    transmission = table.Column<string>(type: "text", nullable: false),
                    drivetrain = table.Column<string>(type: "text", nullable: false),
                    fuel_type = table.Column<string>(type: "text", nullable: false),
                    seats = table.Column<int>(type: "integer", nullable: false),
                    mileage = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    unavailable_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    photo_path = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_cars", x => x.id);
                    table.CheckConstraint("ck_cars_drivetrain", "drivetrain IN ('Fwd', 'Rwd', 'Awd')");
                    table.CheckConstraint("ck_cars_fuel_type", "fuel_type IN ('Petrol', 'Diesel', 'Hybrid', 'Electric')");
                    table.CheckConstraint("ck_cars_status", "status IN ('Available', 'Unavailable', 'Retired')");
                    table.CheckConstraint("ck_cars_transmission", "transmission IN ('Manual', 'Automatic')");
                    table.ForeignKey(
                        name: "fk_cars_categories_category_id",
                        column: x => x.category_id,
                        principalSchema: "catalog",
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_cars_models_model_id",
                        column: x => x.model_id,
                        principalSchema: "fleet",
                        principalTable: "models",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "car_equipment",
                schema: "fleet",
                columns: table => new
                {
                    car_id = table.Column<long>(type: "bigint", nullable: false),
                    equipment_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_car_equipment", x => new { x.car_id, x.equipment_id });
                    table.ForeignKey(
                        name: "fk_car_equipment_cars_car_id",
                        column: x => x.car_id,
                        principalSchema: "fleet",
                        principalTable: "cars",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_car_equipment_equipment_equipment_id",
                        column: x => x.equipment_id,
                        principalSchema: "fleet",
                        principalTable: "equipment",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "car_status_history",
                schema: "fleet",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    car_id = table.Column<long>(type: "bigint", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: false),
                    to_status = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    changed_by = table.Column<long>(type: "bigint", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_car_status_history", x => x.id);
                    table.CheckConstraint("ck_car_status_history_from_status", "from_status IN ('Available', 'Unavailable', 'Retired')");
                    table.CheckConstraint("ck_car_status_history_to_status", "to_status IN ('Available', 'Unavailable', 'Retired')");
                    table.ForeignKey(
                        name: "fk_car_status_history_cars_car_id",
                        column: x => x.car_id,
                        principalSchema: "fleet",
                        principalTable: "cars",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_car_status_history_users_changed_by",
                        column: x => x.changed_by,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "reservations",
                schema: "reservations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    number = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    customer_id = table.Column<long>(type: "bigint", nullable: false),
                    car_id = table.Column<long>(type: "bigint", nullable: false),
                    category_id = table.Column<long>(type: "bigint", nullable: false),
                    transmission = table.Column<string>(type: "text", nullable: false),
                    start_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    end_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    daily_rate = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    days = table.Column<int>(type: "integer", nullable: false, computedColumnSql: "CAST(CEIL(EXTRACT(EPOCH FROM (end_at - start_at)) / 86400) AS integer)", stored: true),
                    total_price = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false, computedColumnSql: "daily_rate * CEIL(EXTRACT(EPOCH FROM (end_at - start_at)) / 86400)", stored: true),
                    penalty_amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    penalty_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reservations", x => x.id);
                    table.CheckConstraint("ck_reservations_status", "status IN ('PendingPayment', 'Confirmed', 'CarIssued', 'LateReturn', 'Completed', 'Cancelled', 'NoShow')");
                    table.CheckConstraint("ck_reservations_transmission", "transmission IN ('Manual', 'Automatic')");
                    table.ForeignKey(
                        name: "fk_reservations_cars_car_id",
                        column: x => x.car_id,
                        principalSchema: "fleet",
                        principalTable: "cars",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reservations_categories_category_id",
                        column: x => x.category_id,
                        principalSchema: "catalog",
                        principalTable: "categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reservations_users_customer_id",
                        column: x => x.customer_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "handover_protocols",
                schema: "reservations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    reservation_id = table.Column<long>(type: "bigint", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    mileage = table.Column<int>(type: "integer", nullable: false),
                    energy_level = table.Column<int>(type: "integer", nullable: false),
                    note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    performed_by = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_handover_protocols", x => x.id);
                    table.CheckConstraint("ck_handover_protocols_energy_level", "energy_level BETWEEN 0 AND 100");
                    table.CheckConstraint("ck_handover_protocols_kind", "kind IN ('Issue', 'Return')");
                    table.ForeignKey(
                        name: "fk_handover_protocols_reservations_reservation_id",
                        column: x => x.reservation_id,
                        principalSchema: "reservations",
                        principalTable: "reservations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_handover_protocols_users_performed_by",
                        column: x => x.performed_by,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payments",
                schema: "reservations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    reservation_id = table.Column<long>(type: "bigint", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false),
                    paid_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_payments", x => x.id);
                    table.ForeignKey(
                        name: "fk_payments_reservations_reservation_id",
                        column: x => x.reservation_id,
                        principalSchema: "reservations",
                        principalTable: "reservations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "reservation_history",
                schema: "reservations",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    reservation_id = table.Column<long>(type: "bigint", nullable: false),
                    @event = table.Column<string>(name: "event", type: "text", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: true),
                    to_status = table.Column<string>(type: "text", nullable: true),
                    old_car_id = table.Column<long>(type: "bigint", nullable: true),
                    new_car_id = table.Column<long>(type: "bigint", nullable: true),
                    old_end_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    new_end_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    penalty_amount = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: true),
                    penalty_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    changed_by = table.Column<long>(type: "bigint", nullable: false),
                    changed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_reservation_history", x => x.id);
                    table.CheckConstraint("ck_reservation_history_event", "event IN ('Created', 'Paid', 'Cancelled', 'Issued', 'Returned', 'MarkedLate', 'MarkedNoShow', 'CarReplaced', 'TermExtended')");
                    table.CheckConstraint("ck_reservation_history_from_status", "from_status IN ('PendingPayment', 'Confirmed', 'CarIssued', 'LateReturn', 'Completed', 'Cancelled', 'NoShow')");
                    table.CheckConstraint("ck_reservation_history_to_status", "to_status IN ('PendingPayment', 'Confirmed', 'CarIssued', 'LateReturn', 'Completed', 'Cancelled', 'NoShow')");
                    table.ForeignKey(
                        name: "fk_reservation_history_cars_new_car_id",
                        column: x => x.new_car_id,
                        principalSchema: "fleet",
                        principalTable: "cars",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reservation_history_cars_old_car_id",
                        column: x => x.old_car_id,
                        principalSchema: "fleet",
                        principalTable: "cars",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_reservation_history_reservations_reservation_id",
                        column: x => x.reservation_id,
                        principalSchema: "reservations",
                        principalTable: "reservations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_reservation_history_users_changed_by",
                        column: x => x.changed_by,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_users_normalized_email",
                schema: "identity",
                table: "users",
                column: "normalized_email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_car_equipment_equipment_id",
                schema: "fleet",
                table: "car_equipment",
                column: "equipment_id");

            migrationBuilder.CreateIndex(
                name: "ix_car_status_history_car_id_changed_at",
                schema: "fleet",
                table: "car_status_history",
                columns: new[] { "car_id", "changed_at" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_car_status_history_changed_by",
                schema: "fleet",
                table: "car_status_history",
                column: "changed_by");

            migrationBuilder.CreateIndex(
                name: "ix_cars_category_id",
                schema: "fleet",
                table: "cars",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_cars_model_id",
                schema: "fleet",
                table: "cars",
                column: "model_id");

            migrationBuilder.CreateIndex(
                name: "ix_cars_registration_number",
                schema: "fleet",
                table: "cars",
                column: "registration_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_categories_name",
                schema: "catalog",
                table: "categories",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_equipment_name",
                schema: "fleet",
                table: "equipment",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_handover_protocols_performed_by",
                schema: "reservations",
                table: "handover_protocols",
                column: "performed_by");

            migrationBuilder.CreateIndex(
                name: "ix_handover_protocols_reservation_id_kind",
                schema: "reservations",
                table: "handover_protocols",
                columns: new[] { "reservation_id", "kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_makes_name",
                schema: "fleet",
                table: "makes",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_models_make_id_name",
                schema: "fleet",
                table: "models",
                columns: new[] { "make_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_payments_reservation_id_paid_at",
                schema: "reservations",
                table: "payments",
                columns: new[] { "reservation_id", "paid_at" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reservation_history_changed_by",
                schema: "reservations",
                table: "reservation_history",
                column: "changed_by");

            migrationBuilder.CreateIndex(
                name: "ix_reservation_history_new_car_id",
                schema: "reservations",
                table: "reservation_history",
                column: "new_car_id");

            migrationBuilder.CreateIndex(
                name: "ix_reservation_history_old_car_id",
                schema: "reservations",
                table: "reservation_history",
                column: "old_car_id");

            migrationBuilder.CreateIndex(
                name: "ix_reservation_history_reservation_id_changed_at",
                schema: "reservations",
                table: "reservation_history",
                columns: new[] { "reservation_id", "changed_at" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_reservations_car_id",
                schema: "reservations",
                table: "reservations",
                column: "car_id");

            migrationBuilder.CreateIndex(
                name: "ix_reservations_category_id",
                schema: "reservations",
                table: "reservations",
                column: "category_id");

            migrationBuilder.CreateIndex(
                name: "ix_reservations_customer_id",
                schema: "reservations",
                table: "reservations",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_reservations_number",
                schema: "reservations",
                table: "reservations",
                column: "number",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "car_equipment",
                schema: "fleet");

            migrationBuilder.DropTable(
                name: "car_status_history",
                schema: "fleet");

            migrationBuilder.DropTable(
                name: "handover_protocols",
                schema: "reservations");

            migrationBuilder.DropTable(
                name: "payments",
                schema: "reservations");

            migrationBuilder.DropTable(
                name: "reservation_history",
                schema: "reservations");

            migrationBuilder.DropTable(
                name: "equipment",
                schema: "fleet");

            migrationBuilder.DropTable(
                name: "reservations",
                schema: "reservations");

            migrationBuilder.DropTable(
                name: "cars",
                schema: "fleet");

            migrationBuilder.DropTable(
                name: "categories",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "models",
                schema: "fleet");

            migrationBuilder.DropTable(
                name: "makes",
                schema: "fleet");

            migrationBuilder.DropIndex(
                name: "ix_users_normalized_email",
                schema: "identity",
                table: "users");

            migrationBuilder.CreateIndex(
                name: "ix_users_normalized_email",
                schema: "identity",
                table: "users",
                column: "normalized_email");
        }
    }
}
