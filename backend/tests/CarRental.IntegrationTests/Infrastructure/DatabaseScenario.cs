using CarRental.Api.Infrastructure.Persistence;
using CarRental.Api.Modules.Reservations.Domain;
using CarRental.Api.SharedKernel.Domain;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Inserts rows with plain SQL inside a transaction that is rolled back on dispose,
/// so database constraints can be tested without domain behavior and tests do not see each other's data.
/// </summary>
internal sealed class DatabaseScenario : IAsyncDisposable
{
    private readonly NpgsqlConnection _connection;
    private readonly NpgsqlTransaction _transaction;
    private long? _modelId;
    private int _sequence;

    private DatabaseScenario(NpgsqlConnection connection, NpgsqlTransaction transaction)
    {
        _connection = connection;
        _transaction = transaction;
    }

    public static async Task<DatabaseScenario> BeginAsync(string connectionString)
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        var transaction = await connection.BeginTransactionAsync();

        return new DatabaseScenario(connection, transaction);
    }

    public async Task<long> InsertCustomerAsync()
    {
        return await ScalarAsync<long>(
            """
            INSERT INTO identity.users (first_name, last_name, email_confirmed, phone_number_confirmed,
                two_factor_enabled, lockout_enabled, access_failed_count)
            VALUES ('Jan', 'Kowalski', false, false, false, false, 0)
            RETURNING id
            """);
    }

    public async Task<long> InsertCategoryAsync(decimal dailyRate = 150m)
    {
        return await ScalarAsync<long>(
            "INSERT INTO catalog.categories (name, daily_rate) VALUES (@name, @rate) RETURNING id",
            ("name", $"Category {NextNumber()}"),
            ("rate", dailyRate));
    }

    public async Task<long> InsertCarAsync(long categoryId, Transmission transmission = Transmission.Manual)
    {
        _modelId ??= await ScalarAsync<long>(
            """
            WITH make AS (INSERT INTO fleet.makes (name) VALUES ('Make') RETURNING id)
            INSERT INTO fleet.models (make_id, name) SELECT id, 'Model' FROM make RETURNING id
            """);

        return await ScalarAsync<long>(
            """
            INSERT INTO fleet.cars (registration_number, model_id, category_id, transmission, drivetrain,
                fuel_type, seats, mileage, status)
            VALUES (@registration, @model, @category, @transmission, 'Fwd', 'Petrol', 5, 0, 'Available')
            RETURNING id
            """,
            ("registration", $"TEST{NextNumber()}"),
            ("model", _modelId.Value),
            ("category", categoryId),
            ("transmission", transmission.ToString()));
    }

    public async Task<long> InsertReservationAsync(
        long customerId,
        long carId,
        long categoryId,
        DateTimeOffset startAt,
        DateTimeOffset endAt,
        ReservationStatus status = ReservationStatus.Confirmed,
        Transmission transmission = Transmission.Manual,
        decimal dailyRate = 150m)
    {
        return await ScalarAsync<long>(
            """
            INSERT INTO reservations.reservations (number, customer_id, car_id, category_id, transmission,
                start_at, end_at, daily_rate, penalty_amount, status, created_at)
            VALUES (@number, @customer, @car, @category, @transmission, @start, @end, @rate, 0, @status, @start)
            RETURNING id
            """,
            ("number", $"R-TEST-{NextNumber()}"),
            ("customer", customerId),
            ("car", carId),
            ("category", categoryId),
            ("transmission", transmission.ToString()),
            ("start", startAt),
            ("end", endAt),
            ("rate", dailyRate),
            ("status", status.ToString()));
    }

    public async Task<(int Days, decimal TotalPrice)> GetPriceAsync(long reservationId)
    {
        await using var command = CreateCommand(
            "SELECT days, total_price FROM reservations.reservations WHERE id = @id",
            ("id", reservationId));
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();

        return (reader.GetInt32(0), reader.GetDecimal(1));
    }

    /// <summary>
    /// Inserts a history row with the given columns; used to verify
    /// <c>ck_reservation_history_event_columns</c>.
    /// </summary>
    public Task<long> InsertHistoryAsync(
        long reservationId,
        long changedBy,
        ReservationEvent @event,
        ReservationStatus? fromStatus = null,
        ReservationStatus? toStatus = null,
        long? oldCarId = null,
        long? newCarId = null,
        DateTimeOffset? oldEndAt = null,
        DateTimeOffset? newEndAt = null,
        decimal? penaltyAmount = null,
        string? penaltyReason = null,
        DateTimeOffset? changedAt = null) =>
        ScalarAsync<long>(
            """
            INSERT INTO reservations.reservation_history (
                reservation_id, event, from_status, to_status, old_car_id, new_car_id,
                old_end_at, new_end_at, penalty_amount, penalty_reason, changed_by, changed_at)
            VALUES (
                @reservation, @event, @from, @to, @oldCar, @newCar,
                @oldEnd, @newEnd, @penaltyAmount, @penaltyReason, @changedBy, @changedAt)
            RETURNING id
            """,
            ("reservation", reservationId),
            ("event", @event.ToString()),
            ("from", (object?)fromStatus?.ToString() ?? DBNull.Value),
            ("to", (object?)toStatus?.ToString() ?? DBNull.Value),
            ("oldCar", (object?)oldCarId ?? DBNull.Value),
            ("newCar", (object?)newCarId ?? DBNull.Value),
            ("oldEnd", (object?)oldEndAt ?? DBNull.Value),
            ("newEnd", (object?)newEndAt ?? DBNull.Value),
            ("penaltyAmount", (object?)penaltyAmount ?? DBNull.Value),
            ("penaltyReason", (object?)penaltyReason ?? DBNull.Value),
            ("changedBy", changedBy),
            ("changedAt", changedAt ?? new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero).AddSeconds(NextNumber())));

    public async Task<T> ScalarAsync<T>(string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = CreateCommand(sql, parameters);

        return (T)(await command.ExecuteScalarAsync())!;
    }

    /// <summary>
    /// EF Core context working inside this scenario's transaction, so it sees the inserted rows and its changes are rolled back too.
    /// </summary>
    public async Task<AppDbContext> CreateDbContextAsync()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_connection)
            .UseSnakeCaseNamingConvention()
            .Options;
        var dbContext = new AppDbContext(options);
        await dbContext.Database.UseTransactionAsync(_transaction);

        return dbContext;
    }

    public async ValueTask DisposeAsync()
    {
        await _transaction.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private NpgsqlCommand CreateCommand(string sql, params (string Name, object Value)[] parameters)
    {
        var command = new NpgsqlCommand(sql, _connection, _transaction);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return command;
    }

    private int NextNumber()
    {
        return ++_sequence;
    }
}
