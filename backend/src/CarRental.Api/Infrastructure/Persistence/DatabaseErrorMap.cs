using ErrorOr;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace CarRental.Api.Infrastructure.Persistence;

/// <summary>
/// Database failures that carry business meaning, mapped to the errors the caller returns for them, e.g.
/// the exclusion constraint on reservation periods to <c>Reservations.Overlap</c>. Failures not listed here
/// are left as exceptions and end up as 500 in the global exception handler.
/// </summary>
/// <remarks>Configure once (e.g. in a <c>static readonly</c> field) and only read afterwards.</remarks>
internal sealed class DatabaseErrorMap
{
    private readonly Dictionary<string, Error> _byConstraint = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Error> _bySqlState = new(StringComparer.Ordinal);
    private Error? _concurrencyConflict;

    /// <summary>
    /// Maps a violation of the named constraint (e.g. <c>ex_reservations_car_period</c>). Takes precedence over
    /// <see cref="OnViolation"/>, so one foreign key can be told apart from the others.
    /// </summary>
    public DatabaseErrorMap OnConstraint(string constraintName, Error error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(constraintName);
        _byConstraint[constraintName] = error;

        return this;
    }

    /// <summary>
    /// Maps every violation with the given SQLSTATE, e.g. <see cref="PostgresErrorCodes.ExclusionViolation"/> (23P01).
    /// </summary>
    public DatabaseErrorMap OnViolation(string sqlState, Error error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sqlState);
        _bySqlState[sqlState] = error;

        return this;
    }

    /// <summary>
    /// Maps an optimistic concurrency conflict: the row's <c>xmin</c> changed since it was read.
    /// </summary>
    public DatabaseErrorMap OnConcurrencyConflict(Error error)
    {
        _concurrencyConflict = error;

        return this;
    }

    /// <summary>Returns the mapped error, or <see langword="null"/> when the failure is not mapped.</summary>
    public Error? Translate(DbUpdateException exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (exception is DbUpdateConcurrencyException)
        {
            return _concurrencyConflict;
        }

        if (exception.InnerException is not PostgresException postgres)
        {
            return null;
        }

        if (postgres.ConstraintName is { } constraint && _byConstraint.TryGetValue(constraint, out var byConstraint))
        {
            return byConstraint;
        }

        return _bySqlState.TryGetValue(postgres.SqlState, out var bySqlState) ? bySqlState : null;
    }
}
