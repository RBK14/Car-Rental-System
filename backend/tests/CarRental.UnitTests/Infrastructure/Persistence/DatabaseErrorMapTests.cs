using CarRental.Api.Infrastructure.Persistence;

using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace CarRental.UnitTests.Infrastructure.Persistence;

public class DatabaseErrorMapTests
{
    private const string CompositeForeignKey = "fk_reservations_cars_car_category_transmission";

    private static readonly Error Overlap = Error.Conflict("Reservations.Overlap", "Overlap.");
    private static readonly Error InvalidReplacementCar = Error.Validation("Reservations.InvalidReplacementCar", "Invalid car.");
    private static readonly Error AnyForeignKey = Error.NotFound("Test.ForeignKey", "Missing reference.");
    private static readonly Error ConcurrentModification = Error.Conflict("Reservations.ConcurrentModification", "Changed.");

    private readonly DatabaseErrorMap _map = new DatabaseErrorMap()
        .OnViolation(PostgresErrorCodes.ExclusionViolation, Overlap)
        .OnViolation(PostgresErrorCodes.ForeignKeyViolation, AnyForeignKey)
        .OnConstraint(CompositeForeignKey, InvalidReplacementCar)
        .OnConcurrencyConflict(ConcurrentModification);

    [Fact]
    public void Translate_MapsBySqlState()
    {
        var error = _map.Translate(DbFailure(PostgresErrorCodes.ExclusionViolation, "ex_reservations_car_period"));

        Assert.Equal(Overlap, error);
    }

    [Fact]
    public void Translate_PrefersConstraintNameOverSqlState()
    {
        Assert.Equal(InvalidReplacementCar, _map.Translate(DbFailure(PostgresErrorCodes.ForeignKeyViolation, CompositeForeignKey)));
        Assert.Equal(AnyForeignKey, _map.Translate(DbFailure(PostgresErrorCodes.ForeignKeyViolation, "fk_other")));
    }

    [Fact]
    public void Translate_MapsConcurrencyConflict()
    {
        var error = _map.Translate(new DbUpdateConcurrencyException("Row changed."));

        Assert.Equal(ConcurrentModification, error);
    }

    [Fact]
    public void Translate_ForUnmappedFailures_ReturnsNull()
    {
        Assert.Null(_map.Translate(DbFailure(PostgresErrorCodes.CheckViolation, "ck_reservations_end_after_start")));
        Assert.Null(_map.Translate(new DbUpdateException("No inner exception.")));
        Assert.Null(new DatabaseErrorMap().Translate(new DbUpdateConcurrencyException("Row changed.")));
    }

    private static DbUpdateException DbFailure(string sqlState, string constraintName) =>
        new(
            "Save failed.",
            new PostgresException("Violation.", "ERROR", "ERROR", sqlState, constraintName: constraintName));
}
