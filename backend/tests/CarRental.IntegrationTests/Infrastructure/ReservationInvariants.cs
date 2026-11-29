using CarRental.Api.Modules.Reservations.Domain;

using Npgsql;

namespace CarRental.IntegrationTests.Infrastructure;

/// <summary>
/// Checks of the stored state that must hold after any sequence of operations, also concurrent ones (RT-01, RT-02).
/// They read the database directly, so they see what was committed, not what an endpoint answered.
/// </summary>
internal static class ReservationInvariants
{
    /// <summary>Number of active reservations (the set of the exclusion constraint) of the car.</summary>
    public static async Task<int> CountActiveReservationsOfCarAsync(CarRentalApiFactory factory, long carId)
    {
        var active = ReservationStatuses.Active.Select(status => status.ToString()).ToArray();

        return (int)await ScalarAsync<long>(
            factory,
            "SELECT count(*) FROM reservations.reservations WHERE car_id = @car AND status = ANY(@active)",
            ("car", carId),
            ("active", active));
    }

    /// <summary>Number of reservations of the car with the car at a customer (Car issued or Late return, RB-26).</summary>
    public static async Task<int> CountRentalsInProgressOfCarAsync(CarRentalApiFactory factory, long carId)
    {
        var inRental = ReservationStatuses.InRental.Select(status => status.ToString()).ToArray();

        return (int)await ScalarAsync<long>(
            factory,
            "SELECT count(*) FROM reservations.reservations WHERE car_id = @car AND status = ANY(@inRental)",
            ("car", carId),
            ("inRental", inRental));
    }

    public static async Task<int> CountPaymentsAsync(CarRentalApiFactory factory, long reservationId) =>
        (int)await ScalarAsync<long>(
            factory,
            "SELECT count(*) FROM reservations.payments WHERE reservation_id = @id",
            ("id", reservationId));

    public static async Task<ReservationStatus> GetStatusAsync(CarRentalApiFactory factory, long reservationId) =>
        Enum.Parse<ReservationStatus>(await ScalarAsync<string>(
            factory,
            "SELECT status FROM reservations.reservations WHERE id = @id",
            ("id", reservationId)));

    /// <summary>
    /// RB-19 and RT-02: the history entries that change the status form one chain from creation to the current status:
    /// the first starts from nothing, each next one starts where the previous ended, the last ends at the stored status.
    /// </summary>
    public static async Task AssertHistoryChainAsync(CarRentalApiFactory factory, long reservationId)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(
            """
            SELECT event, from_status, to_status
            FROM reservations.reservation_history
            WHERE reservation_id = @id AND to_status IS NOT NULL
            ORDER BY changed_at, id
            """,
            connection);
        command.Parameters.AddWithValue("id", reservationId);

        var chain = new List<(string Event, string? From, string To)>();
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                chain.Add((reader.GetString(0), reader.IsDBNull(1) ? null : reader.GetString(1), reader.GetString(2)));
            }
        }

        Assert.NotEmpty(chain);
        Assert.Equal(nameof(ReservationEvent.Created), chain[0].Event);
        Assert.Null(chain[0].From);
        for (var index = 1; index < chain.Count; index++)
        {
            Assert.True(
                chain[index].From == chain[index - 1].To,
                $"History entry {chain[index].Event} starts from {chain[index].From}, but the previous one ended at {chain[index - 1].To}.");
        }

        Assert.Equal((await GetStatusAsync(factory, reservationId)).ToString(), chain[^1].To);
    }

    private static async Task<T> ScalarAsync<T>(
        CarRentalApiFactory factory,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(factory.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return (T)(await command.ExecuteScalarAsync())!;
    }
}
